using System.Collections.Generic;
using Links;

namespace Parser.Expr.Library
{
    public class CompSC : ExprListSC
    {
        public int c1;
        public int c2;

        public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
        {
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);

            int indx = 5;

            LinkGroup links1 = ParentFunction.LC.Links(this, Children[1]);
            LinkGroup links2 = ParentFunction.LC.Links(this, Children[2]);

            breadcrumbs.Add(links1, Breadcrumbs.BType.Enter);
            c1 = Children[1].Evaluate(table, breadcrumbs);
            breadcrumbs.Add(links1, Breadcrumbs.BType.Exit, c1);

            breadcrumbs.Add(links2, Breadcrumbs.BType.Enter);
            c2 = Children[2].Evaluate(table, breadcrumbs);
            breadcrumbs.Add(links2, Breadcrumbs.BType.Exit);

            if (c1 < c2)
                indx = 3;
            else if (c1 == c2)
                indx = 4;

            LinkGroup links3 = ParentFunction.LC.Links(this, Children[indx]);

            breadcrumbs.Add(links3, Breadcrumbs.BType.Enter);
            val = Children[indx].Evaluate(table, breadcrumbs);
            breadcrumbs.Add(links3, Breadcrumbs.BType.Exit, val);

            breadcrumbs.Add(this, Breadcrumbs.BType.Exit, c1, c2, val);
            return val;
        }
    }
}