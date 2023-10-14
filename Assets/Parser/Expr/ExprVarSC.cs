using System.Collections.Generic;
using Function;
using Links;
using Vector;

namespace Parser.Expr
{
    public class ExprVarSC : ExprSC
    {
        public string ID;
        public string Scope;
        public bool scoped;

        //note. It is probably impossible to reference a 0 argument function without using parens. 
        // it should not be like this. fix later.

        public SemanticController Source;

        public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
        {
            LinkGroup l = ParentFunction.LC.Links(Source, this);
            if (table.ContainsKey(ID))
            {
                val = table[ID];
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter, table[ID]);
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return table[ID];
            }

            if (Source is ValDeclSC sc)
            {
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = sc.value;
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            }

            if (Source is FunctionDeclSC declSc)
            {
                breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
                val = declSc.Evaluate(new List<int>(), breadcrumbs);
                breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
                return val;
            } // if (source is exprlistsemanticcontroller)

            breadcrumbs.Add(l, Breadcrumbs.BType.Enter);
            val = (Source as ExprListSC).Evaluate(table, breadcrumbs);
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
            return val;
        }
    }
}