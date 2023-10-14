using System.Collections.Generic;

namespace Parser.Expr.Library
{
    public class ModSC : ExprListSC
    {
        public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
        {
            return TypeTwoEval(table, breadcrumbs, "%");
        }
    }
}