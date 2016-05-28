using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


public class ExprLiteralSC : ExprSC {

    public override int Evaluate(SortedDictionary<string, int> A, Breadcrumbs breadcrumbs) {
        breadcrumbs.Add(this, Breadcrumbs.BType.Enter, val);
        return val;
    }
}

