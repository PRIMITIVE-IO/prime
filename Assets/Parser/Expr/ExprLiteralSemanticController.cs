using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprLiteralSemanticController : ExprSemanticController
{
    public int Value;

    public override int Evaluate(SortedDictionary<string, int> A, List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        breadcrumbs.Add(new KeyValuePair<SemanticController, int>(this, 0));

        val = Value;
        return Value;
    }



}

