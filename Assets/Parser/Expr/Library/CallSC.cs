using System.Collections.Generic;
using System.Linq;
using Function;
using Links;
using Object;
using Vector;

namespace Parser.Expr.Library
{
    public class CallSC : ExprListSC
    {
        public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs)
        {
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
            int[] args = new int[Children.Count - 1];

            for (int i = 1; i < Children.Count; ++i)
                args[i - 1] = Children[i].Evaluate(table, breadcrumbs);

            SemanticController k = ST.GetSC(symb, scope);

            LinkGroup links = null;
            if (Children[0].GetComponent<ExprVarSC>().scoped)
            {
                ObjectSC osc = ST.GetSC("", scope).GetComponent<ObjectSC>();
                links = osc.LC.Links(this, k);
            }
            else
                links = ParentFunction.LC.Links(this, k);

            breadcrumbs.Add(links, Breadcrumbs.BType.Enter, args);

            int ret = 0;
            if (k is FunctionDeclSC cast)
            {
                ++ParentFunction.RecursiveDepth;
                ret = cast.Evaluate(args.ToList(), breadcrumbs);
                --ParentFunction.RecursiveDepth;
            }
            else
                ret = ((ValDeclSC)k).value;

            breadcrumbs.Add(links, Breadcrumbs.BType.Exit, ret);

            val = ret;

            breadcrumbs.Add(this, Breadcrumbs.BType.Exit, ret);

            return ret;
        }
    }
}