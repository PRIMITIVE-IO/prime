using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class FunctionDeclSC : SemanticController {
    public bool priv;
    public string ID;
    public string Scope;
    public List<string> Parameters;
    public ExprSC Expr;
    public int result;
    public FunctionDeclGC fdgc;
    public LinkController LC;

    //state variable
    public int RecursiveDepth = 0;

    Dictionary<SemanticController, SemanticController> helper(ExprSC me) {
        var ret = new Dictionary<SemanticController, SemanticController>();

        if (me is ExprListSC) {
            var wev = (ExprListSC)me;
            for (int i = 1; i < wev.Children.Count; ++i) {
                var cap = helper(wev.Children[i]);
                foreach (var fruit in cap)
                    ret.Add(fruit.Key, fruit.Value);
            }

            if (me is CallSC) {
                var k = (CallSC)me;
                if (k.Children.Count > 0 && ST.Contains(k.symb, k.scope)) {
                    SemanticController fdsc = ST.GetSC(k.symb, k.scope);
                    if (fdsc is FunctionDeclSC)
                        ret.Add(k, (FunctionDeclSC)fdsc);

                    //FunctionDeclSC fs2 = ret[k];
                    //ret.Add(new KeyValuePair<ExprListSC, FunctionDeclSC>(k, fdsc));

                    //int i = 10;
                }
            }
        }
        else if (me is ExprLetSC) {
            var cast = (ExprLetSC)me;
            var cap = helper(cast.Expr);
            foreach (var fruit in cap)
                ret.Add(fruit.Key, fruit.Value);

            foreach (var binding in cast.Bindings) {
                var capture = helper(binding.Value);
                foreach (var v in capture)
                    ret.Add(v.Key, v.Value);
            }
        }
        else if (me is ExprVarSC) {
            var cast = (ExprVarSC)me;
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
    //void RecursiveLinkToArgs(ExprSC esc, Breadcrumbs breadcrumbs) {
    //    if (esc is ExprLetSC) {
    //        var cast = esc as ExprLetSC;
    //        foreach (var b in cast.Bindings) {
    //            RecursiveLinkToArgs(b.Value, breadcrumbs);
    //        }
    //        RecursiveLinkToArgs(cast.Expr, breadcrumbs);
    //    } else if (esc is ExprListSC && !(esc is EmptyList)) {
    //        var cast = esc as ExprListSC;
    //        for (int i = 1; i < cast.Children.Count; ++i) {
    //            RecursiveLinkToArgs(cast.Children[i], breadcrumbs);
    //        }
    //        //warning: no value even though there probably should be. 
    //        breadcrumbs.Add(psc.LC.Links(this, cast), Breadcrumbs.BType.Enter);
    //    }
    //}

    public int Evaluate(List<int> values, Breadcrumbs breadcrumbs, ProgramSC psc) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
        SortedDictionary<string, int> t = new SortedDictionary<string, int>();

        if (values != null) {
            for (int i = 0; i < values.Count; ++i)
                t[Parameters[i]] = values[i];

            if (!(Expr is ExprLetSC)) {
                var kk = psc.LC.Links(this, Expr);
                breadcrumbs.Add(kk, Breadcrumbs.BType.Enter, values.ToArray());
            }
            else {
                var kk = psc.LC.Links(Expr, (Expr as ExprLetSC).Expr);
                breadcrumbs.Add(kk, Breadcrumbs.BType.Enter, values.ToArray());
            }
        }

        int a = Expr.Evaluate(t, breadcrumbs, psc);

        breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a);

        result = a;
        return a;
    }

    public void LinkIntraFunction(ExprSC parent, LinkController LC) {
        if (parent is ExprLetSC) {
            var cast = parent as ExprLetSC;

            //link parent's child and bindings
            LinkIntraFunction(cast.Expr, LC);
            foreach (var binding in cast.Bindings)
                LinkIntraFunction(binding.Value, LC);

            //link parent to its child
            // write this...? -> was warning ("not doing this");

        }
        else if (parent is ExprListSC) {
            var cast = parent as ExprListSC;

            for (int i = 1; i < cast.Children.Count; ++i) {
                //link ExprLet to all of its parents;
                if (!(cast.Children[i] is ExprLetSC)) {
                    LinkGroup lg = Items.NewLinkGroup("linkGroupExprLetSem");
                    lg.transform.SetParent(cast.transform, false);
                    lg.parentIO = cast.GetComponent<Monad>().GetIOGC(); // reference for graphical error;

                    // RELINK
                    //   lg.Add(cast.GetComponent<Function>().inputWPs[i - 1]);
                    //     if (cast.Children[i].GetComponent<Function>())
                    //       lg.Add(cast.Children[i].GetComponent<Function>().returnWP);

                    LC.links.Add(new KeyValuePair<SemanticController, SemanticController>(cast, cast.Children[i]), lg);
                }

                //link parent's children
                LinkIntraFunction(cast.Children[i], LC);
            }
        }

    }

    public int Score(ProgramSC psc, bool externalOnly) {
        int score = 0;
        CallGC caller;
        FunctionDeclGC receiver;

        // score with SysIO;
        foreach (var dependency in psc.MainFunction.Deps) {
            caller = dependency.Key.GetComponent<CallGC>();
            receiver = dependency.Value.GetComponent<FunctionDeclGC>();
            if (receiver == this && caller.GetIOGC().parentFDGC != this)
                score++;
        }

        // score with all objects in program;
        foreach (ObjectSC obj in psc.Objects)
            foreach (FunctionDeclSC fsc in obj.Functions)
                foreach (var dependency in fsc.Deps) {
                    caller = dependency.Key.GetComponent<CallGC>();
                    receiver = dependency.Value.GetComponent<FunctionDeclGC>();
                    if (receiver == this && caller.GetIOGC().parentFDGC != this)
                        if (!externalOnly || caller.GetIOGC().parentFDGC.parentObj != fdgc.parentObj)
                            score++;

                }

        score += fdgc.callList.Count;
        return score;
    }

}
