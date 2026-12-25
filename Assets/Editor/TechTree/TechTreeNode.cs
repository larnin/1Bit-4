using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class TechTreeNode : NodeBase
{
    public const float margin = 20;
    public const float size = 200;

    protected TechTreeGraphView m_graphView;

    public virtual void Initialize(string nodeName, TechTreeGraphView view, Vector2 position, bool createID = true)
    {
        if (createID)
            ID = Guid.NewGuid().ToString();
        NodeName = nodeName;

        SetPosition(new Rect(position, Vector2.zero));

        m_graphView = view;
        SetBaseGraphView(view);

        mainContainer.AddToClassList("tech-node__main-container");
        extensionContainer.AddToClassList("tech-node__extension-container");

        mainContainer.style.width = size - 2 * margin;
        mainContainer.style.height = size - 2 * margin;

        UpdateStyle();
    }


    public virtual void Draw()
    {
        /* TITLE CONTAINER */

        TextField dialogueNameTextField = SystemEditorUtility.CreateTextField(NodeName, null, callback =>
        {
            TextField target = (TextField)callback.target;

            target.value = callback.newValue.RemoveSpecialCharacters();

            NodeName = target.value;
        });

        dialogueNameTextField.AddClasses(
            "tech-node__text-field",
            "tech-node__text-field__hidden",
            "tech-node__filename-text-field"
        );

        titleContainer.Clear();
        titleContainer.Insert(0, dialogueNameTextField);
        dialogueNameTextField.style.flexGrow = 1;

        RefreshExpandedState();
    }

    protected virtual void UpdateStyle() { }
}
