using UnityEngine;
using System.Collections;

public abstract class SemanticController : MonoBehaviour
{
    protected Main SetMain; 

    protected void Awake() {
        SetMain = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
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

