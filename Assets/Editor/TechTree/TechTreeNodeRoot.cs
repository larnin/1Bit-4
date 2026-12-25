using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class TechTreeNodeRoot : TechTreeNode
{
    public override void Draw()
    {
        /* TITLE CONTAINER */

        Label labelName = new Label(NodeName);
        labelName.style.paddingBottom = 8;
        labelName.style.paddingLeft = 8;
        labelName.style.paddingRight = 8;
        labelName.style.paddingTop = 8;

        titleContainer.Insert(0, labelName);


        /* OUTPUT CONTAINER */
        Port outputPort = this.CreatePort("Out", Orientation.Horizontal, Direction.Output, Port.Capacity.Multi);

        outputContainer.Add(outputPort);

        RefreshExpandedState();
    }

    protected override void UpdateStyle()
    {
        Color backgroundColor = new Color(0.1f, 0.3f, 0.1f);
        Color borderColor = new Color(0.1f, 0.5f, 0.1f);

        mainContainer.style.backgroundColor = backgroundColor;
        mainContainer.style.borderBottomColor = borderColor;
        mainContainer.style.borderLeftColor = borderColor;
        mainContainer.style.borderRightColor = borderColor;
        mainContainer.style.borderTopColor = borderColor;

        float smallRadius = 2;
        float largeRadius = 15;

        mainContainer.style.borderBottomLeftRadius = smallRadius;
        mainContainer.style.borderBottomRightRadius = largeRadius;
        mainContainer.style.borderTopLeftRadius = smallRadius;
        mainContainer.style.borderTopRightRadius = largeRadius;
    }
}
