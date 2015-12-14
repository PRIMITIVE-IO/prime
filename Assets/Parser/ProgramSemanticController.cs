using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Threading;

public class ProgramSemanticController : SemanticController
{

    public List<ObjectSemanticController> Objects = new List<ObjectSemanticController>();


    public FunctionDeclSemanticController MainFunction;

    public void Execute(List<KeyValuePair<SemanticController, int>> breadcrumbs)
    {
        int i = MainFunction.Evaluate(null, breadcrumbs);
        Debug.Log(i);
    }

    void Start()
    {
    }

    void Update()
    {
    }
}

