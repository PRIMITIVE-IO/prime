using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public abstract class ExprListSC : ExprSC {
    public List<ExprSC> Children = new List<ExprSC>();

    public List<string> VariablesNeededByThis() {
        List<string> vars = new List<string>();

        for (int child = 1; child < Children.Count; ++child)
            if (Children[child] is ExprVarSC)
                vars.Add(((ExprVarSC)Children[child]).ID);

        return vars;
    }

    string Symb;
    public string symb
    {
        get
        {
            if (Symb == null && Children.Count > 0)
                Symb = ((ExprVarSC)Children[0]).ID;

            return Symb;
        }
    }

    string Scope;
    public string scope
    {
        get
        {
            if (Scope == null && Children.Count > 0)
                Scope = ((ExprVarSC)Children[0]).Scope;

            return Scope;
        }
    }

}

