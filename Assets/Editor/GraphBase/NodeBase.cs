using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

public class NodeBase : Node
{
    public string ID { get; set; }
    public string NodeName { get; set; }

    GraphView m_baseGraphView;

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        evt.menu.AppendAction("Disconnect Input Port", actionEvent => DisconnectInputPorts());
        evt.menu.AppendAction("Disconnect Output Port", actionEvent => DisconnectOutputPorts());

        base.BuildContextualMenu(evt);
    }


    public void DisconnectAllPorts()
    {
        DisconnectInputPorts();
        DisconnectOutputPorts();
    }

    private void DisconnectInputPorts()
    {
        DisconnectPorts(inputContainer);
    }

    private void DisconnectOutputPorts()
    {
        DisconnectPorts(outputContainer);
    }

    private void DisconnectPorts(VisualElement container)
    {
        foreach (Port port in container.Children())
        {
            if (!port.connected)
            {
                continue;
            }

            m_baseGraphView.DeleteElements(port.connections);
        }
    }

    public virtual VisualElement GetDetailElement()
    {
        return null;
    }

    protected void SetBaseGraphView(GraphView graphView)
    {
        m_baseGraphView = graphView;
    }
}
