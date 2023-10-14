using System.Collections.Generic;
using Links;

namespace Parser.Expr
{
    public class ExprLetSC : ExprSC
    {
        //note: I eventually might want to do compile-side checking that there is not a conflict with variable names

        public ExprSC Expr;

        public SortedDictionary<string, ExprSC> Bindings = new();

        public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
        {
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

            foreach (var v in Bindings)
            {
                int i = v.Value.Evaluate(table, breadcrumbs);
                LinkGroup links = ParentFunction.LC.Links(v.Value, Expr);
                breadcrumbs.Add(links, Breadcrumbs.BType.Enter, i);

                table.Add(v.Key, i);
            }

            int ret = Expr.Evaluate(table, breadcrumbs);

            breadcrumbs.Add(this, Breadcrumbs.BType.Exit, ret);

            return ret;
        }
    }
}