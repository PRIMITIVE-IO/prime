using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class AddSC : ExprListSC {

    public override int Evaluate(SortedDictionary<string, int> table, Breadcrumbs breadcrumbs) {
        return TypeTwoEval(table, breadcrumbs, "+");
    }
    
}

