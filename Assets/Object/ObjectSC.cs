using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class ObjectSC : SemanticController {

    public List<FunctionDeclSC> Functions = new List<FunctionDeclSC>();
    public List<ValDeclSC> Vals = new List<ValDeclSC>();
    public string ID;
    public ObjectGC ogc;
    public ProgramSC psc;
    public LinkController LC;

    //public void AddVals(List<ValDeclSC> vals)
    //{
    //    foreach (var v in vals)
    //    {
    //        v.transform.SetParent(transform;
    //        valDecls.Add(v);
    //    }
    //}

}
