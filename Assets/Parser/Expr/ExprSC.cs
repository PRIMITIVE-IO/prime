using System.Collections.Generic;
using Function;

namespace Parser.Expr
{
    public abstract class ExprSC : SemanticController
    {
        public abstract int
            Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs); //make this more general later

        public FunctionDeclSC ParentFunction;

        public int val;
    }
}