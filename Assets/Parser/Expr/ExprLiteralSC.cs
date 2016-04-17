using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprLiteralSC : ExprSC {
    public int Value;

    public override int Evaluate(SortedDictionary<string, int> A, Breadcrumbs breadcrumbs, ProgramSC psc) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter, Value);

        val = Value;
        return Value;
    }



}

