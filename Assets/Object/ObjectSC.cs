using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class ObjectSC : SemanticController {

    public List<FunctionDeclSC> Functions = new List<FunctionDeclSC>();
    public List<ValDeclSemanticController> Vals = new List<ValDeclSemanticController>();
    public string ID;
    public ObjectGC ogc;
    public ProgramSC psc;

    //public void AddVals(List<ValDeclSemanticController> vals)
    //{
    //    foreach (var v in vals)
    //    {
    //        v.transform.parent = transform;
    //        valDecls.Add(v);
    //    }
    //}

}
