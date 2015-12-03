using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* OBJECT: Object that contains two Membranes for function interaction and a Nucleus for data storage.
 * Modeled after Eukaryotic cell (o)
 * Cloned Objects stack on one another to simulate base and iterations of OOP objects;
 */

public class OBJ : MonoBehaviour {
    
    //  Persistent Objects;
    public Membrane pubMem;
    public Membrane privMem;
    public Nucleus nucleus;
    public TypogenicText label;
    public List<OBJ> ObjStack = new List<OBJ>(); // list of cloned objs;
    public List<LinkContainer> extLinks = new List<LinkContainer>(); // list of links that are external to object and need updating;

    // Animation Vars;
    public float myAlpha; // current obj rotation relative to main fan;

    // INIT Functions;
    void Awake() {
        //create membranes;
        GameObject outMemGO = new GameObject();
        outMemGO.tag = "MEMBRANE";
        outMemGO.name = "PublicMembrane";
        outMemGO.transform.parent = transform;
        pubMem = outMemGO.AddComponent<Membrane>();
        pubMem.pub = true;
        pubMem.parentObj = this;

        GameObject inMemGO = new GameObject();
        inMemGO.tag = "MEMBRANE";
        inMemGO.name = "PrivateMembrane";
        inMemGO.transform.parent = transform;
        privMem = inMemGO.AddComponent<Membrane>();
        privMem.parentObj = this;

        //create nucleus;
        GameObject newNuc = new GameObject();
        newNuc.tag = "NUCLEUS";
        newNuc.name = newNuc.tag;
        newNuc.transform.parent = transform;
        nucleus = newNuc.AddComponent<Nucleus>();

        // create label;
        label = Items.NewText(name, 1, 0, 25f, TTextAlignment.Center, true);
        label.transform.parent.parent = transform;
        label.gameObject.SetActive(false);
    }

    void Start() {
        StartCoroutine(CenterMem(pubMem, 0));
        StartCoroutine(CenterMem(privMem, 0));
    }


    public void LoadFunctionsFromAST(List<FunctionDeclSemanticController> functions)
    {
        //ignore nucleus for now.
        foreach (FunctionDeclSemanticController f in functions)
        {
            //newFC = Items.NewFunctCont(f.ID, true);
            GameObject functContGO = f.gameObject;
            functContGO.tag = "FUNCTCONT";
            functContGO.name = f.ID;
            FunctCont functCont = functContGO.AddComponent<FunctCont>();

            functCont.baseFC = true;
            functCont.AddIO();

            if (f.priv)
                privMem.AddFunctCont(functCont);
            else
                pubMem.AddFunctCont(functCont);

            functCont.LoadFunctFromAST(f.Expr, f.Parameters);
            functCont.parentObj = this;

            functCont.Explode(false, true, 0, false, false);

        }
        pubMem.StartCoroutine(pubMem.Fan(0));
        privMem.StartCoroutine(privMem.Fan(0));
    }

    public void LoadLinkagesFromAST()
    {
        foreach (FunctCont f in pubMem.functCList)
        {
            var fsc = f.GetComponent<FunctionDeclSemanticController>();
            //load main linkeage
            //int totalInpWPs = 0;
            //foreach (var dependency in fsc.Deps)
            //{
            //    totalInpWPs += dependency.Value.GetComponent<FunctCont>().ioFunct.inputWPs.Count - 1;
            //}

            
            foreach (var dependency in fsc.Deps)
            {
                CallFunct caller = dependency.Key.GetComponent<CallFunct>();

                caller.LinkABbyClass(dependency.Value.GetComponent<FunctCont>());
            }

        }
    }

    //public void LoadFunctionsFromString(string objBlock) {
    //    // Load Nucleus Data;
    //    string nucLine = StringParse.TextAfterChar(StringParse.GetLine(objBlock, "Nucleus"), ":");
    //    List<string> nucInts = StringParse.ParseCommaString(nucLine);
    //    for (int ii = 0; ii < nucInts.Count; ii += 2) {
    //        nucleus.AddData(nucInts[ii], int.Parse(nucInts[ii + 1]));
    //    }

    //    // Load Function Data;
    //    FunctCont newFC;
    //    List<string> nameAndPV;
    //    while (objBlock.Contains("/Function")) {
    //        // load new FC and place in membrane;
    //        nameAndPV = StringParse.ParseCommaString(StringParse.TextAfterChar(StringParse.GetLine((objBlock), "Function"), ":"));
    //        newFC = Items.NewFunctCont(nameAndPV[0], true);
    //        if (nameAndPV[1] == "P") {
    //            pubMem.AddFunctCont(newFC);
    //        }
    //        else {
    //            privMem.AddFunctCont(newFC);
    //        }

    //        // load functions from block;
    //        newFC.LoadFunctFromString(StringParse.Block(objBlock, "Function", "/Function"));
    //        newFC.parentObj = this;

    //        objBlock = StringParse.ChopBlock(objBlock, "/Function");
    //    }

    //    foreach (FunctCont fC in pubMem.functCList) {
    //        fC.Explode(false, true, 0,false,false);
    //    }
    //    foreach (FunctCont fC2 in privMem.functCList) {
    //        fC2.Explode(false, true, 0,false,false);
    //    }

    //    pubMem.StartCoroutine(pubMem.Fan(0));
    //    privMem.StartCoroutine(privMem.Fan(0));
    //}

    // ACTION Functions;
    //public OBJ Clone() {
    //    OBJ cloneOBJ = Items.NewObj(name + "1");
    //    foreach (DataVec dat in nucleus.varList) {
    //        cloneOBJ.nucleus.AddData(dat.parentWay.name, int.Parse(dat.labelText.Text));
    //    }

    //    foreach (FunctCont fc in pubMem.functCList) {
    //        pubMem.functCList.Add(fc.Clone());
    //    }
    //    ObjStack.Add(cloneOBJ);
    //    return cloneOBJ;
    //}

    public IEnumerator CenterMem(Membrane passMem, int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Centerer(passMem, 1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Centerer(passMem, 1f);
    }
    
    public void SetState(int passState, int passCD) {
        nucleus.StartCoroutine(nucleus.SetState(passState, passCD));
    }

    // ANIMATION Functions;
    void Centerer(Membrane passMem, float lerp) {
        // find extreme angle - divide in half and center membrane;
        float centAng = CenterAng(passMem);
        passMem.transform.localRotation = Quaternion.Lerp(passMem.transform.localRotation, Quaternion.Euler(new Vector3(0f, -centAng, 0f)), lerp);
        foreach (LinkContainer link in extLinks) {
            if (link.gameObject.activeInHierarchy) {
                link.StartCoroutine(link.UpdateLink());
            }
        }
    }

    float CenterAng(Membrane passMem) {
        float testAng = 0f;
        foreach(FunctCont fC in passMem.functCList) {
            if (fC.transform.localEulerAngles.y > testAng) {
                testAng = fC.transform.localEulerAngles.y;
            }
        }

        return testAng*.5f;
    }

}
