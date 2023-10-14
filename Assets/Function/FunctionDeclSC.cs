using System.Collections.Generic;
using Links;
using Object;
using Parser;
using Parser.Expr;
using Parser.Expr.Library;
using Vector;

namespace Function
{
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
        public int RecursiveDepth;

        Dictionary<SemanticController, SemanticController> helper(ExprSC me) {
            var ret = new Dictionary<SemanticController, SemanticController>();

            if (me is ExprListSC wev) {
                for (int i = 1; i < wev.Children.Count; ++i) {
                    var cap = helper(wev.Children[i]);
                    foreach (var fruit in cap)
                        ret.Add(fruit.Key, fruit.Value);
                }

                if (wev is CallSC sc) {
                    if (sc.Children.Count > 0 && ST.Contains(sc.symb, sc.scope)) {
                        SemanticController fdsc = ST.GetSC(sc.symb, sc.scope);
                        if (fdsc is FunctionDeclSC declSc)
                            ret.Add(sc, declSc);

                        //FunctionDeclSC fs2 = ret[k];
                        //ret.Add(new KeyValuePair<ExprListSC, FunctionDeclSC>(k, fdsc));

                        //int i = 10;
                    }
                }
            }
            else if (me is ExprLetSC sc) {
                var cap = helper(sc.Expr);
                foreach (var fruit in cap)
                    ret.Add(fruit.Key, fruit.Value);

                foreach (var binding in sc.Bindings) {
                    var capture = helper(binding.Value);
                    foreach (var v in capture)
                        ret.Add(v.Key, v.Value);
                }
            }
            else if (me is ExprVarSC cast) {
                if (cast.Source is ValDeclSC)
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
                deps = helper(Expr);
                return deps;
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

        public int Evaluate(List<int> values, Breadcrumbs breadcrumbs) {
            breadcrumbs.Add(this, Breadcrumbs.BType.Enter);
            SortedDictionary<string, int> t = new SortedDictionary<string, int>();

            if (values != null) {
                for (int i = 0; i < values.Count; ++i)
                    t[Parameters[i]] = values[i];

                if (!(Expr is ExprLetSC sc)) {
                    LinkGroup kk = LC.Links(this, Expr);
                    breadcrumbs.Add(kk, Breadcrumbs.BType.Enter, values.ToArray());
                }
                else {
                    LinkGroup kk = LC.Links(sc, sc.Expr);
                    breadcrumbs.Add(kk, Breadcrumbs.BType.Enter, values.ToArray());
                }
            }

            int a = Expr.Evaluate(t, breadcrumbs);

            breadcrumbs.Add(this, Breadcrumbs.BType.Exit, a);

            result = a;
            return a;
        }

        public int Score(ProgramSC psc, bool externalOnly) {
            int score = 0;
            CallGC caller;
            FunctionDeclGC receiver;

            // score with SysIO;
            foreach (var dependency in psc.MainFunction.Deps) {
                caller = dependency.Key.GetComponent<CallGC>();
                receiver = dependency.Value.GetComponent<FunctionDeclGC>();
                if (receiver == this && caller.ioFunct.parentFDGC != this)
                    score++;
            }

            // score with all objects in program;
            foreach (ObjectSC obj in psc.Objects)
            foreach (FunctionDeclSC fsc in obj.Functions)
            foreach (var dependency in fsc.Deps) {
                caller = dependency.Key.GetComponent<CallGC>();
                receiver = dependency.Value.GetComponent<FunctionDeclGC>();
                if (receiver == this && caller.ioFunct.parentFDGC != this)
                    if (!externalOnly || caller.ioFunct.parentFDGC.parentObj != fdgc.parentObj)
                        score++;

            }

            score += fdgc.callList.Count;
            return score;
        }

    }
}
