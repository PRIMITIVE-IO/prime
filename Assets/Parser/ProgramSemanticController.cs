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
        //int i = 0 ;
        //Thread t = new Thread(() => { i = MainFunction.Evaluate(null); });
        //t.Start();

        //t.Join();
        //new Thread (MainFunction.Evaluate(null)).Start();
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

