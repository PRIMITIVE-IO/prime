using UnityEngine;
using System.Collections;

public abstract class SemanticController : MonoBehaviour
{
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

