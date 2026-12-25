using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class TechTreeNodeUnlockable : TechTreeNode
{
    public override void Draw()
    {
        base.Draw();

        Port inputPort = this.CreatePort("In", Orientation.Horizontal, Direction.Input, Port.Capacity.Single);
        inputContainer.Add(inputPort);

        Port outputPort = this.CreatePort("Out", Orientation.Horizontal, Direction.Output, Port.Capacity.Multi);
        outputContainer.Add(outputPort);
    }

    protected override void UpdateStyle()
    {
        Color backgroundColor = new Color(0.1f, 0.1f, 0.2f);
        Color borderColor = new Color(0.1f, 0.2f, 0.4f);

        mainContainer.style.backgroundColor = backgroundColor;
        mainContainer.style.borderBottomColor = borderColor;
        mainContainer.style.borderLeftColor = borderColor;
        mainContainer.style.borderRightColor = borderColor;
        mainContainer.style.borderTopColor = borderColor;
    }

    public override VisualElement GetDetailElement()
    {
        VisualElement block = new VisualElement();

        

        return block;
    }
}
