using System.Collections.Generic;
using Function;
using Links;
using Parser;
using Vector;

namespace Object
{
    public class ObjectSC : SemanticController
    {
        public List<FunctionDeclSC> Functions = new();
        public List<ValDeclSC> Vals = new();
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
}