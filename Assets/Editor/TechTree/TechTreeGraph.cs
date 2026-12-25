using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine.UIElements;

public class TechTreeGraph : EditorWindow
{
    TechTreeGraphView m_graphView;
    TechTreeDetailWindow m_detailWindow;

    [MenuItem("Game/Tech Tree")]
    public static TechTreeGraph Open()
    {
        return GetWindow<TechTreeGraph>("Tech Tree");
    }

    public TechTreeGraphView GetGraphView()
    {
        return m_graphView;
    }

    private void OnEnable()
    {
        AddGraphView();

        AddStyles();

        Load();
    }

    private void AddGraphView()
    {
        m_graphView = new TechTreeGraphView(this);

        m_graphView.StretchToParentSize();

        VisualElement horizontal = SystemEditorUtility.CreateHorizontalLayout();
        horizontal.style.flexGrow = 2;

        VisualElement element = new VisualElement();
        element.style.minHeight = new StyleLength(new Length(50, LengthUnit.Percent));
        element.style.flexGrow = 2;
        element.Add(m_graphView);

        horizontal.Add(element);

        VisualElement sideVertical = new VisualElement();
        sideVertical.style.width = 300;

        VisualElement sideMenu = new VisualElement();
        sideMenu.style.flexGrow = 1;
        m_detailWindow = new TechTreeDetailWindow();
        m_detailWindow.SetParent(sideMenu);
        sideVertical.Add(sideMenu);

        horizontal.Add(sideVertical);

        rootVisualElement.Add(horizontal);
    }

    private void AddStyles()
    {
        rootVisualElement.AddStyleSheets("TechTree/TechTreeVariables.uss");
    }

    public void SetCurrentNodes(List<TechTreeNode> nodes)
    {
        if (m_detailWindow != null)
            m_detailWindow.SetNodes(nodes);
    }

    public void Save()
    {

    }

    void Load()
    {

    }
}
