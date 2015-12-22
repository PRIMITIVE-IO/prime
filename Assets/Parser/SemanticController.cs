using UnityEngine;
using System.Collections;

public abstract class SemanticController : Controller
{

    public string Original = "";

    public void ReCompile(string fromText) {
        //Parser miniParser = new Parser(fromText, 0);
        //miniParser.GetGenericSC(this, transform);

    }



    SymbolTable st;

    public SymbolTable ST
    {
        get
        {
            return st;
        }
        set
        {
            st = value;
        }
    }
}

