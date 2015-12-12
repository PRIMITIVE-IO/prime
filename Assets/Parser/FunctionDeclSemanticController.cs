using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class FunctionDeclSemanticController : SemanticController
{
    public bool priv;
    public string ID;
    public string Scope;
    public List<Param> Parameters;
    public ExprSemanticController Expr;
    public int result;

    Dictionary<ExprListSemanticController, FunctionDeclSemanticController> helper(ExprSemanticController me)
    {
        var ret = new Dictionary<ExprListSemanticController, FunctionDeclSemanticController>();

        if (me is ExprListSemanticController)
        {
            var wev = (ExprListSemanticController)me;
            for (int i = 1; i < wev.Children.Count; ++i)
            {
                var cap = helper(wev.Children[i]);
                foreach (var fruit in cap)
                {
                    ret.Add(fruit.Key, fruit.Value);
                }
            }

            if (me is GenericCallSemanticController)
            {

                var k = (GenericCallSemanticController)me;


                if (k.Children.Count > 0 && ST.Contains(k.symb, k.scope))
                {
                    FunctionDeclSemanticController fdsc = (FunctionDeclSemanticController)ST.GetSC(k.symb, k.scope);
                    ret.Add(k, fdsc);


                    //FunctionDeclSemanticController fs2 = ret[k];
                    //ret.Add(new KeyValuePair<ExprListSemanticController, FunctionDeclSemanticController>(k, fdsc));


                    //int i = 10;

                }


            }
        }
        else if (me is LetExprSemanticController)
        {
            var cast = (LetExprSemanticController)me;
            var cap = helper(cast.Expr);
            foreach (var fruit in cap)
            {
                ret.Add(fruit.Key, fruit.Value);
            }

            foreach (var binding in cast.Bindings)
            {
                var capture = helper(binding.Value);
                foreach (var v in capture)
                {
                    ret.Add(v.Key, v.Value);
                }
            }

        }


        return ret;
    }

    Dictionary<ExprListSemanticController, FunctionDeclSemanticController> deps;
    public Dictionary<ExprListSemanticController, FunctionDeclSemanticController> Deps
    {
        get
        {
            if (deps != null)
            {
                return deps;
            }
            else
            {
                deps = helper(Expr);
                return deps;
            }
        }
    }

    public int Evaluate(List<int> values, List<KeyValuePair<SemanticController, int>> breadcrumbs) 
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));
        SortedDictionary<string, int> t = new SortedDictionary<string, int>();

        if (values != null)
        {
            for (int i = 0; i < values.Count; ++i)
            {
                t[Parameters[i].ID] = values[i];
            }
        }

        int a = Expr.Evaluate(t, breadcrumbs);
        //while (true)
        //{
        //    lock (Parallel.locker)
        //    {
        //        if (Parallel.message == "done")
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 1));
        result = a;
        return a;
                
    }

}
