using System.Collections.Generic;
using Links;

namespace Parser.Expr
{
    public abstract class ExprListSC : ExprSC
    {
        public List<ExprSC> Children = new();

        public List<string> VariablesNeededByThis()
        {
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

        protected int TypeTwoEval(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs, string op)
        {
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

            LinkGroup links1 = ParentFunction.LC.Links(this, Children[1]);
            LinkGroup links2 = ParentFunction.LC.Links(this, Children[2]);

            breadcrumbs.Add(links1, Breadcrumbs.BType.Enter);
            int a1 = Children[1].Evaluate(table, breadcrumbs);
            breadcrumbs.Add(links1, Breadcrumbs.BType.Exit, a1);

            breadcrumbs.Add(links2, Breadcrumbs.BType.Enter);
            int a2 = Children[2].Evaluate(table, breadcrumbs);
            breadcrumbs.Add(links2, Breadcrumbs.BType.Exit, a2);

            int result = 0;
            if (op == "+")
                result = a1 + a2;
            else if (op == "-")
                result = a1 - a2;
            else if (op == "*")
                result = a1 * a2;
            else if (op == "%")
                result = a1 % a2;

            breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a1, a2, result);

            return result;
        }
    }
}