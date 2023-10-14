using System;
using System.Collections.Generic;

namespace Parser.Expr.Library
{
    public class EmptyList : ExprListSC
    {
        public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
        {
            throw new NotImplementedException();
        }
    }
}