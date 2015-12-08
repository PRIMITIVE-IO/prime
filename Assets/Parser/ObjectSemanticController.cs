using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class ObjectSemanticController : SemanticController
{
    public List<FunctionDeclSemanticController> Functions = new List<FunctionDeclSemanticController>();

    public List<ValDeclSemanticController> Vals = new List<ValDeclSemanticController>();

    public string ID;


    //public void AddVals(List<ValDeclSemanticController> vals)
    //{
    //    foreach (var v in vals)
    //    {
    //        v.transform.parent = transform;
    //        valDecls.Add(v);
    //    }
    //}

}
