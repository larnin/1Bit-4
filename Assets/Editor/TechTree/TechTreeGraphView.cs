using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class TechTreeGraphView : GraphView
{
    TechTreeGraph m_editorWindow;

    List<TechTreeNode> m_nodes = new List<TechTreeNode>();
    TechTreeNodeRoot m_startNode;

    public TechTreeGraphView(TechTreeGraph editorWindow)
    {
        m_editorWindow = editorWindow;

        AddManipulators();
        AddGridBackground();
        AddStyles();

        OnElementsDeleted();
        OnElementMoved();

        AddStartNode();

        schedule.Execute(UpdateSelection).Every(100);
    }

    public TechTreeGraph GetWindow()
    {
        return m_editorWindow;
    }

    private void AddGridBackground()
    {
        GridBackground gridBackground = new GridBackground();

        gridBackground.StretchToParentSize();

        Insert(0, gridBackground);
    }

    private void AddStyles()
    {
        this.AddStyleSheets(
            "TechTree/TechTreeGraphViewStyles.uss",
            "TechTree/TechTreeNodeStyles.uss"
        );
    }

    void OnElementsDeleted()
    {
        deleteSelection = (operationName, askUser) =>
        {
            Type edgeType = typeof(Edge);

            List<TechTreeNode> nodesToDelete = new List<TechTreeNode>();
            List<Edge> edgesToDelete = new List<Edge>();

            foreach (GraphElement selectedElement in selection)
            {
                if (selectedElement is TechTreeNode node)
                {
                    if (node == m_startNode)
                        continue;

                    nodesToDelete.Add(node);

                    continue;
                }

                if (selectedElement.GetType() == edgeType)
                {
                    Edge edge = (Edge)selectedElement;

                    edgesToDelete.Add(edge);

                    continue;
                }
            }

            DeleteElements(edgesToDelete);

            foreach (TechTreeNode nodeToDelete in nodesToDelete)
            {
                RemoveNode(nodeToDelete);

                nodeToDelete.DisconnectAllPorts();

                RemoveElement(nodeToDelete);
            }
        };
    }

    Vector2Int GetNodeGridPos(TechTreeNode node)
    {
        var rect = node.GetPosition();
        Vector2 pos = rect.min;
        pos.x -= TechTreeNode.margin;
        pos.y -= TechTreeNode.margin;

        pos /= TechTreeNode.size;
        return new Vector2Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y));
    }

    void SetNodeGridPos(TechTreeNode node, Vector2Int gridPos)
    {
        Vector2 pos = new Vector2(gridPos.x * TechTreeNode.size + TechTreeNode.margin, gridPos.y * TechTreeNode.size + TechTreeNode.margin);

        var rect = new Rect(pos, new Vector2(TechTreeNode.size - 2 * TechTreeNode.margin, TechTreeNode.size - 2 * TechTreeNode.margin));

        node.SetPosition(rect);
    }

    bool IsPosFree(Vector2Int pos, int maxNodeIndex)
    {
        maxNodeIndex = Mathf.Min(m_nodes.Count, maxNodeIndex);

        for(int i = 0; i < maxNodeIndex; i++)
        {
            var nodePos = GetNodeGridPos(m_nodes[i]);
            if (pos == nodePos)
            return false;
        }
        return true;
    }

    Vector2Int GetPosAround(Vector2Int pos, int index)
    {
        if (index == 0)
            return pos;

        Rotation dir = Rotation.rot_0;
        int maxStep = 1;
        int countStep = 0;
        int countDirection = 0;
        Vector2Int currentPos = pos;
        for(int i = 0; i < index; i++)
        {
            currentPos += RotationEx.ToVectorInt(dir);
            countStep++;
            if(countStep >= maxStep)
            {
                countStep = 0;
                dir = RotationEx.Add(dir, Rotation.rot_90);
                countDirection++;
                if (countDirection >= 2)
                {
                    countDirection = 0;
                    maxStep++;
                }
            }
        }
        return currentPos;
    }

    void OnElementMoved()
    {
        graphViewChanged = (changes) =>
        {
            for(int i = 0; i < m_nodes.Count; i++)
            {
                var node = m_nodes[i];

                Vector2Int pos = GetNodeGridPos(node);
                for(int j = 0; j <= i; j++)
                {
                    var testPos = GetPosAround(pos, j);
                    if(IsPosFree(testPos, i))
                    {
                        pos = testPos;
                        break;
                    }
                }

                SetNodeGridPos(node, pos);
            }

            return changes;
        };
    }

    void UpdateSelection()
    {
        List<TechTreeNode> nodes = new List<TechTreeNode>();

        foreach (var s in selection)
        {
            var n = s as TechTreeNode;

            if (n != null)
                nodes.Add(n);
        }

        m_editorWindow.SetCurrentNodes(nodes);
    }

    public void AddNode(TechTreeNode node)
    {
        m_nodes.Add(node);
    }

    public void RemoveNode(TechTreeNode node)
    {
        m_nodes.Remove(node);
    }

    private void AddStartNode()
    {
        var node = CreateNode("Root", TechTreeNodeType.Root, new Vector2(TechTreeNode.margin, TechTreeNode.margin), false, false);
        node.Draw();
        m_startNode = node as TechTreeNodeRoot;
        AddNode(m_startNode);
        AddElement(node);
    }

    private void AddManipulators()
    {
        SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        this.AddManipulator(CreateNodeContextualMenu("Add Node", TechTreeNodeType.Unlockable));
    }

    private IManipulator CreateNodeContextualMenu(string actionTitle, TechTreeNodeType dialogueType)
    {
        string name = "New Node";
        if (dialogueType == TechTreeNodeType.Unlockable)
            name = "New Unlockable";
        else return null;

        ContextualMenuManipulator contextualMenuManipulator = new ContextualMenuManipulator(
            menuEvent => menuEvent.menu.AppendAction(actionTitle, actionEvent => AddElement(CreateNode(name, dialogueType, GetLocalMousePosition(actionEvent.eventInfo.localMousePosition))))
        );

        return contextualMenuManipulator;
    }

    public TechTreeNode CreateNode(string nodeName, TechTreeNodeType dialogueType, Vector2 position, bool shouldDraw = true, bool addList = true)
    {
        Type nodeType = null;

        if (dialogueType == TechTreeNodeType.Root)
            nodeType = typeof(TechTreeNodeRoot);
        else if (dialogueType == TechTreeNodeType.Unlockable)
            nodeType = typeof(TechTreeNodeUnlockable);

        if (nodeType == null)
            return null;

        TechTreeNode node = (TechTreeNode)Activator.CreateInstance(nodeType);

        node.Initialize(nodeName, this, position);

        if (shouldDraw)
            node.Draw();

        if (addList)
            AddNode(node);

        var gridPos = GetNodeGridPos(node);
        for (int i = 0; i < m_nodes.Count; i++)
        {
            var testPos = GetPosAround(gridPos, i);
            if(IsPosFree(testPos, m_nodes.Count - 1))
            {
                SetNodeGridPos(node, testPos);
                break;
            }
        }

        node.RefreshExpandedState();

        return node;
    }

    public Vector2 GetLocalMousePosition(Vector2 mousePosition, bool isSearchWindow = false)
    {
        Vector2 worldMousePosition = mousePosition;

        if (isSearchWindow)
        {
            worldMousePosition = m_editorWindow.rootVisualElement.ChangeCoordinatesTo(m_editorWindow.rootVisualElement.parent, mousePosition - m_editorWindow.position.position);
        }

        Vector2 localMousePosition = contentViewContainer.WorldToLocal(worldMousePosition);

        return localMousePosition;
    }

    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        List<Port> compatiblePorts = new List<Port>();

        ports.ForEach(port =>
        {
            if (startPort.node is TechTreeNodeUnlockable && port.node is TechTreeNodeRoot)
                return;

            if (startPort == port)
                return;

            if (startPort.node == port.node)
                return;

            if (startPort.direction == port.direction)
                return;

            compatiblePorts.Add(port);
        });

        return compatiblePorts;
    }

    void SetEdgeStyle(Edge edge)
    {
        Color borderColor = new Color(.8f, .8f, .8f);

        edge.style.borderLeftColor = borderColor;
        edge.style.borderBottomColor = borderColor;
        edge.style.borderRightColor = borderColor;
        edge.style.borderTopColor = borderColor;
    }

    void Clean()
    {
        foreach (var node in m_nodes)
            RemoveElement(node);

        var elements = edges.ToList();
        foreach (var element in elements)
        {
            if (element is Edge)
                RemoveElement(element as Edge);
        }

        m_nodes.Clear();

        m_startNode = null;
    }

    public void Load()
    {
        Clean();

    }

    static TechTreeNode GetFromID(List<TechTreeNode> nodes, string id)
    {
        foreach (var node in nodes)
        {
            if (node.ID == id)
                return node;
        }

        return null;
    }
}
