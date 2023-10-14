using System.Collections.Generic;

namespace Parser.Expr
{
    public class ExprLiteralSC : ExprSC
    {
        public override int Evaluate(SortedDictionary<string, int> A, Breadcrumbs breadcrumbs)
        {
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter, val);
            return val;
        }
    }
}