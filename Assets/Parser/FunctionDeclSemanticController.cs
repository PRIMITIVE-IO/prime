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
            

            if (wev.Children.Count > 0 && ST.Contains(wev.symb, wev.scope))
                ret.Add(wev, (FunctionDeclSemanticController)ST.GetSC(wev.symb, wev.scope));

            foreach (var child in wev.Children)
            {
                var cap = helper(child);
                foreach (var fruit in cap)
                {
                    ret.Add(fruit.Key, fruit.Value);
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

    public int Evaluate(List<int> values, List<SemanticController> breadcrumbs) 
    {
        breadcrumbs.Add(this);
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

        result = a;
        return a;
                
    }

}
