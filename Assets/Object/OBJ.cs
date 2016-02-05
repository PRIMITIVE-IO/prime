using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/* OBJECT: Object that contains two Membranes for function interaction and a Nucleus for data storage.
 * Modeled after Eukaryotic cell (o)
 * Cloned Objects stack on one another to simulate base and iterations of OOP objects;
 */

public class OBJ : MonoBehaviour {

    // Persistent Objects;
    // Internal;
    public Membrane pubMem;
    public Membrane privMem;
    public Nucleus nucleus;
    public Text label;

    // External;
    public OBJGroup parentObjGroup;
    public List<LinkGroup> extLinkGs = new List<LinkGroup>();
    public List<OBJ> extObjs = new List<OBJ>();

    // Clones;
    public List<OBJ> ObjStack = new List<OBJ>(); // list of cloned objs;

    // Animation Vars;
    public float myAlpha; // current obj rotation relative to main fan;

    // State Vars;
    bool exp = true;
    bool collidersOn = true;
    public bool mounted = false;
    public int uniqueScore = 0;
    public int mode = 1;  // 0 - even / 1 - directed;

    // INIT Functions;
    void Awake() {
        //create membranes;
        GameObject outMemGO = new GameObject();
        outMemGO.tag = "MEMBRANE";
        outMemGO.name = "PublicMembrane";
        outMemGO.transform.SetParent(transform, false);
        pubMem = outMemGO.AddComponent<Membrane>();
        pubMem.pub = true;
        pubMem.parentObj = this;
        pubMem.InitMemLink1();

        GameObject inMemGO = new GameObject();
        inMemGO.tag = "MEMBRANE";
        inMemGO.name = "PrivateMembrane";
        inMemGO.transform.SetParent(transform, false);
        privMem = inMemGO.AddComponent<Membrane>();
        privMem.parentObj = this;
        privMem.InitMemLink1();
        privMem.LinkPrivPub();

        //create nucleus;
        GameObject newNuc = new GameObject();
        newNuc.tag = "NUCLEUS";
        newNuc.name = newNuc.tag;
        newNuc.transform.SetParent(transform, false);
        nucleus = newNuc.AddComponent<Nucleus>();
        nucleus.parentObj = this;

        // create label;
        label = Items.NewText(name, true, 80, TextAnchor.MiddleLeft);
        label.transform.SetParent(transform, false);
        label.transform.Rotate(Vector3.forward * -90f);
    }

    public void LoadFunctionsFromAST(List<FunctionDeclSemanticController> functions, LinkController LC) {
        //ignore nucleus for now.
        FunctCont newFC;
        foreach (FunctionDeclSemanticController f in functions) {
            newFC = Items.NewFunctCont(f.gameObject, f.ID, true);

            if (f.priv)
                privMem.functCList.Add(newFC);
            else
                pubMem.functCList.Add(newFC);

            newFC.LoadFunctFromAST(f.Expr, f.Parameters);
            newFC.parentObj = this;

            newFC.Explode(false, true, 0, false);

            // Clean up functionC contents;
            newFC.Comb();

            /*
            foreach(CallFunct callF in newFC.callList)
                if (transform.InverseTransformPoint(callF.transform.position).x < 0f)
                    callF.Mirror();
                    */

            // Link Internally;
            f.LinkIntraFunction(f.Expr, LC);
        }

    }

    public void LoadNucleusFromAST(List<ValDeclSemanticController> vals) {
        foreach (ValDeclSemanticController v in vals)
            nucleus.AddData(v);

    }

    // ACTION Functions;
    public void Explode(bool passExp, int passCD) {
        exp = passExp;

        foreach (LinkGroup lG in extLinkGs)
            lG.Show(passExp);

        if (exp) {
            mode = 1;
            privMem.gameObject.SetActive(true);
        }
        else
            mode = 0;

        if (privMem.gameObject.activeInHierarchy)
            privMem.StartCoroutine(privMem.Explode(passExp, passCD));
        pubMem.StartCoroutine(pubMem.Explode(passExp, passCD));

        nucleus.StartCoroutine(nucleus.Explode(passExp, passCD));

        float sclr = 1f * Settings.globalScale;
        if (label.fontSize > 400)
            sclr = ((float)label.fontSize / 400f) * Settings.globalScale;

        if (exp)
            label.transform.localScale = new Vector3(.01f * sclr, .01f * sclr, .01f * sclr);
        else {
            label.transform.localScale = new Vector3(.005f * sclr, .005f * sclr, .005f * sclr);
            foreach (StraightLink sL in pubMem.intObjLinks)
                if (sL.myLGs.Count > 0)
                    sL.Show(true, true);
        }

    }

    public void SetState(int passState, int passCD) {
        nucleus.StartCoroutine(nucleus.SetState(passState, passCD));
    }

    public void EnableColliders(bool passEnable) {
        if (passEnable != collidersOn) {
            collidersOn = passEnable;
            foreach (FunctCont fC in pubMem.functCList)
                fC.ShowAllBounds(passEnable);

            foreach (FunctCont fC in privMem.functCList)
                fC.ShowAllBounds(passEnable);
        }
    }

    // ANIMATION Functions;
    public void Centerer(Membrane passMem, float lerp) {
        // find extreme angle - divide in half and center membrane;
        float centAng = CenterAng(passMem);
        passMem.transform.localRotation = Quaternion.Lerp(passMem.transform.localRotation, Quaternion.Euler(new Vector3(0f, -centAng, 0f)), lerp);

    }

    float CenterAng(Membrane passMem) {
        if (mode == 1) {
            float testAng = 0f;
            foreach (FunctCont fC in passMem.functCList)
                if (fC.transform.localEulerAngles.y > testAng)
                    testAng = fC.transform.localEulerAngles.y;

            return testAng * .5f;
        }
        return 0;
    }

    public void UpdateAllExtLinkGs() {
        foreach (LinkGroup linkG in extLinkGs)
            if (linkG.gameObject.activeInHierarchy)
                linkG.StartCoroutine(linkG.UpdateLinks());
    }
}
