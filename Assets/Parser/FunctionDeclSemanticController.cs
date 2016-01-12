using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class FunctionDeclSemanticController : SemanticController {
    public bool priv;
    public string ID;
    public string Scope;
    public List<string> Parameters;
    public ExprSemanticController Expr;
    public int result;

    //state variable
    public int RecursiveDepth = 0;

    Dictionary<SemanticController, SemanticController> helper(ExprSemanticController me) {
        var ret = new Dictionary<SemanticController, SemanticController>();

        if (me is ExprListSemanticController) {
            var wev = (ExprListSemanticController)me;
            for (int i = 1; i < wev.Children.Count; ++i) {
                var cap = helper(wev.Children[i]);
                foreach (var fruit in cap)
                    ret.Add(fruit.Key, fruit.Value);
            }

            if (me is GenericCallSemanticController) {
                var k = (GenericCallSemanticController)me;
                if (k.Children.Count > 0 && ST.Contains(k.symb, k.scope)) {
                    SemanticController fdsc = ST.GetSC(k.symb, k.scope);
                    if (fdsc is FunctionDeclSemanticController)
                        ret.Add(k, (FunctionDeclSemanticController)fdsc);

                    //FunctionDeclSemanticController fs2 = ret[k];
                    //ret.Add(new KeyValuePair<ExprListSemanticController, FunctionDeclSemanticController>(k, fdsc));

                    //int i = 10;
                }
            }
        }
        else if (me is ExprLetSemanticController) {
            var cast = (ExprLetSemanticController)me;
            var cap = helper(cast.Expr);
            foreach (var fruit in cap)
                ret.Add(fruit.Key, fruit.Value);

            foreach (var binding in cast.Bindings) {
                var capture = helper(binding.Value);
                foreach (var v in capture)
                    ret.Add(v.Key, v.Value);
            }
        }
        else if (me is ExprVarSemanticController) {
            var cast = (ExprVarSemanticController)me;
            if (cast.Source is ValDeclSemanticController)
                ret.Add(cast.Source, cast);
        }
        return ret;
    }

    Dictionary<SemanticController, SemanticController> deps;

    public Dictionary<SemanticController, SemanticController> Deps
    {
        get
        {
            if (deps != null)
                return deps;
            else {
                deps = helper(Expr);
                return deps;
            }
        }
    }

    //useless function :(
    //void RecursiveLinkToArgs(ExprSemanticController esc, Breadcrumbs breadcrumbs) {
    //    if (esc is ExprLetSemanticController) {
    //        var cast = esc as ExprLetSemanticController;
    //        foreach (var b in cast.Bindings) {
    //            RecursiveLinkToArgs(b.Value, breadcrumbs);
    //        }
    //        RecursiveLinkToArgs(cast.Expr, breadcrumbs);
    //    } else if (esc is ExprListSemanticController && !(esc is EmptyList)) {
    //        var cast = esc as ExprListSemanticController;
    //        for (int i = 1; i < cast.Children.Count; ++i) {
    //            RecursiveLinkToArgs(cast.Children[i], breadcrumbs);
    //        }
    //        //warning: no value even though there probably should be. 
    //        breadcrumbs.Add(SetMain.LC.Links(this, cast), Breadcrumbs.BType.Enter);
    //    }
    //}

    public int Evaluate(List<int> values, Breadcrumbs breadcrumbs) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
        SortedDictionary<string, int> t = new SortedDictionary<string, int>();

        if (values != null) {
            for (int i = 0; i < values.Count; ++i)
                t[Parameters[i]] = values[i];

            if (!(Expr is ExprLetSemanticController)) {
                var kk = SetMain.LC.Links(this, Expr);
                breadcrumbs.Add(kk, Breadcrumbs.BType.Enter, values.ToArray());
            }
            else {
                var kk = SetMain.LC.Links(Expr, (Expr as ExprLetSemanticController).Expr);
                breadcrumbs.Add(kk, Breadcrumbs.BType.Enter, values.ToArray());
            }
        }

        int a = Expr.Evaluate(t, breadcrumbs);

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a);

        result = a;
        return a;
    }
}
