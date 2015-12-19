using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public abstract class ExprListSemanticController : ExprSemanticController
{
    public List<ExprSemanticController> Children = new List<ExprSemanticController>();
    
    public List<string> VariablesNeededByThis() {
        List<string> vars = new List<string>();

        for (int child = 1; child < Children.Count; ++child) {
            if (Children[child] is ExprVarSemanticController) {
                vars.Add(((ExprVarSemanticController)Children[child]).ID); 
            }
        }

        return vars;
    }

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

