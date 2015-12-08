using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public abstract class ExprListSemanticController : ExprSemanticController
{
    public List<ExprSemanticController> Children = new List<ExprSemanticController>();


    string Symb; 
    public string symb
    {
        get
        {
            if (Symb == null && Children.Count > 0)
            {
                Symb = ((ExprVarSemanticController)Children[0]).ID; 
            }
            return Symb;
        }
    }
    string Scope; 
    public string scope
    {
        get
        {
            if (Scope == null && Children.Count > 0)
            {
                Scope = ((ExprVarSemanticController)Children[0]).Scope;
            }
            return Scope;
        }
    }
    //public override int Evaluate(SortedDictionary<string, int> table, List<SemanticController> breadcrumbs)
    //{
    //    breadcrumbs.Add(this);
    //    //string symb = ((ExprVarSemanticController)Children[0]).ID;
    //    //string scope = ((ExprVarSemanticController)Children[0]).Scope;
    //    if (scope == "op")
    //    {
    //        if (symb == "+")
    //        {
    //            int sum = 0;
    //            for (int i = 1; i < Children.Count; ++i)
    //            {
    //                sum += Children[i].Evaluate(table, breadcrumbs);
    //            }
    //            return sum;
    //        }
    //        else if (symb == "-")
    //        {
    //            if (Children.Count == 2)
    //                return -Children[1].Evaluate(table, breadcrumbs);


    //            int sum = Children[1].Evaluate(table, breadcrumbs);
    //            for (int i = 2; i < Children.Count; ++i)
    //            {
    //                sum -= Children[i].Evaluate(table, breadcrumbs);
    //            }
    //            return sum;
    //        }
    //        else if (symb == "*")
    //        {
    //            int prod = 1;
    //            for (int i = 1; i < Children.Count; ++i)
    //            {
    //                prod *= Children[i].Evaluate(table, breadcrumbs);
    //            }
    //            return prod;
    //        }
    //        else if (symb == "comp")
    //        {
    //            if (Children[1].Evaluate(table, breadcrumbs) < Children[2].Evaluate(table, breadcrumbs))
    //            {
    //                return Children[3].Evaluate(table, breadcrumbs);
    //            }
    //            else if (Children[1].Evaluate(table, breadcrumbs) == Children[2].Evaluate(table, breadcrumbs))
    //            {
    //                return Children[4].Evaluate(table, breadcrumbs);
    //            }
    //            else
    //            {
    //                return Children[5].Evaluate(table, breadcrumbs);
    //            }
    //        }
    //        else if (symb == "if")
    //        {
    //            //if (Children[1].Evaluate(table) != 0)
    //            //{
    //            //    return Children[2].Evaluate(table);
    //            //}
    //            //else
    //            //{
    //            //    return Children[3].Evaluate(table);
    //            //}
    //            throw new NotImplementedException();
    //            return 0;
    //        }
    //        else if (symb == "&")
    //        {
    //            return Children[1].Evaluate(table, breadcrumbs) & Children[2].Evaluate(table, breadcrumbs);
    //        }
    //        else if (symb == "|")
    //        {
    //            return Children[1].Evaluate(table, breadcrumbs) | Children[2].Evaluate(table, breadcrumbs);
    //        }
    //        else if (symb == "!")
    //        {
    //            if (Children[1].Evaluate(table, breadcrumbs) == 0)
    //                return 1;
    //            else return 0;
    //        }
    //        else if (symb == "=")
    //        {
    //            if (Children[1].Evaluate(table, breadcrumbs) == Children[2].Evaluate(table, breadcrumbs))
    //            {
    //                return 1;
    //            }
    //            else return 0;
    //        }
    //        else if (symb == "<")
    //        {
    //            if (Children[1].Evaluate(table, breadcrumbs) < Children[2].Evaluate(table, breadcrumbs))
    //            {
    //                return 1;
    //            }
    //            else return 0;
    //        }
    //        else if (symb == ">")
    //        {
    //            if (Children[1].Evaluate(table, breadcrumbs) > Children[2].Evaluate(table, breadcrumbs))
    //            {
    //                return 1;
    //            }
    //            else return 0;
    //        }
    //        else if (symb == "%")
    //        {
    //            return Children[1].Evaluate(table, breadcrumbs) % Children[2].Evaluate(table, breadcrumbs);
    //        }
    //        else //if (symb == "^")
    //        {
    //            return Children[1].Evaluate(table, breadcrumbs) ^ Children[2].Evaluate(table, breadcrumbs);
    //        }
    //    }
    //    else
    //    {
    //        List<int> args = new List<int>(); //needs to be more general later.
    //        for (int i = 1; i < Children.Count; ++i)
    //        {
    //            args.Add(Children[i].Evaluate(table, breadcrumbs));
    //        }

    //        var k = ST.GetSC(symb, scope);
    //        int ret = ((FunctionDeclSemanticController)k).Evaluate(args, breadcrumbs);

    //        return ret;
    //    }
        
    //}

    public override List<ExprSemanticController> AllChildren()
    {
        var l = new List<ExprSemanticController>();
        for (int i = 1; i < Children.Count; ++i)
        {
            var cap = Children[i].AllChildren();
            foreach (var thing in cap)
            {
                l.Add(thing);
            }
        }
        l.Add(this);
        return l;
    }

    public List<ExprSemanticController> DirectChildren()
    {
        var l = new List<ExprSemanticController>();
        for (int i = 1; i < Children.Count; ++i)
        {
            l.Add(Children[i]);
        }
        return l;
    }
}

