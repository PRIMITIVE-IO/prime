using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public abstract class ExprListSemanticController : ExprSemanticController
{
    public List<ExprSemanticController> Children = new List<ExprSemanticController>();


    string Symb; 
    public string symb
    {
        get
        {
            if (Symb == null && Children.Count > 0)
            {
                Symb = ((ExprVarSemanticController)Children[0]).ID; 
            }
            return Symb;
        }
    }
    string Scope; 
    public string scope
    {
        get
        {
            if (Scope == null && Children.Count > 0)
            {
                Scope = ((ExprVarSemanticController)Children[0]).Scope;
            }
            return Scope;
        }
    }

    public override List<ExprSemanticController> AllChildren()
    {
        var l = new List<ExprSemanticController>();
        for (int i = 1; i < Children.Count; ++i)
        {
            var cap = Children[i].AllChildren();
            foreach (var thing in cap)
            {
                l.Add(thing);
            }
        }
        l.Add(this);
        return l;
    }

    public List<ExprSemanticController> DirectChildren()
    {
        var l = new List<ExprSemanticController>();
        for (int i = 1; i < Children.Count; ++i)
        {
            l.Add(Children[i]);
        }
        return l;
    }
}

