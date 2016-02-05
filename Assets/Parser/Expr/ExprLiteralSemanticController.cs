using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprLiteralSemanticController : ExprSemanticController {
    public int Value;

    public override int Evaluate(SortedDictionary<string, int> A, Breadcrumbs breadcrumbs, ProgramSemanticController psc) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter, Value);

        val = Value;
        return Value;
    }



}

