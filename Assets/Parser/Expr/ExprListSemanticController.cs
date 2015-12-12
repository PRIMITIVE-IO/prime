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


}

