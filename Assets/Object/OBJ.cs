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
    public Quaternion myAlpha; // current obj rotation relative to main fan;
    public Vector3 toPosition;
    public Vector3 fromPosition = Vector3.zero;

    // State Vars;
    public bool exp = true;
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
        label = Items.NewText(name, true, 80, TextAnchor.MiddleLeft, true);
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

            newFC.Explode(false, true, false, null);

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
    public void Explode(bool passExp, Animation anim) {
        // Explode - all functions/vars are visible and full size / Collapse - Public Functions are miniture and visible - set from based on current position;
        exp = passExp;
        EnableColliders(false);
        fromPosition = transform.localPosition;

        // Declare mode for mem reference (directed/fan) / Show hide privem;
        if (exp) {
            mode = 1;
            privMem.gameObject.SetActive(true);

            // retract parent OBJ;     
            if (pubMem.AllCollapsed() && privMem.AllCollapsed()) {
                // Parent OBJ is fully collapsed and can be set to min radius relative to main;
                parentObjGroup.SetObjR();
                toPosition = new Vector3(-parentObjGroup.minObjR * Mathf.Sin(myAlpha.eulerAngles.y * Mathf.PI / 180f), 0f, -parentObjGroup.minObjR * Mathf.Cos(myAlpha.eulerAngles.y * Mathf.PI / 180f));
            }
            else {
                // retract parent OBJ to distance of tallest functionC;
                toPosition = new Vector3(-(pubMem.memR + parentObjGroup.defaultMinObjR) * Mathf.Sin(myAlpha.eulerAngles.y * Mathf.PI / 180f), 0f, -(pubMem.memR + parentObjGroup.defaultMinObjR) * Mathf.Cos(myAlpha.eulerAngles.y * Mathf.PI / 180f));
                parentObjGroup.SetLargestObjR();
            }
        }
        else {
            mode = 0;
            toPosition = new Vector3(-parentObjGroup.exp * parentObjGroup.minCollapsedObjR * Mathf.Sin(myAlpha.eulerAngles.y * Mathf.PI / 180f), 0f, -parentObjGroup.exp * parentObjGroup.minCollapsedObjR * Mathf.Cos(myAlpha.eulerAngles.y * Mathf.PI / 180f));
        }

        // Animate explode/collapse of membranes/nucleus;
        if (privMem.gameObject.activeInHierarchy)
            privMem.Explode(passExp, anim);
        pubMem.Explode(passExp, anim);
        nucleus.exp = passExp;
        if (anim != null)
            anim.lerperList.Add(nucleus.Exploder);
        else
            nucleus.Exploder(1f);

        // Grow/shrink object label;
        float sclr = 1f * Settings.globalScale;
        if (label.fontSize > 400)
            sclr = ((float)label.fontSize / 400f) * Settings.globalScale;
        if (exp)
            label.transform.localScale = new Vector3(.01f * sclr, .01f * sclr, .01f * sclr);
        else {
            label.transform.localScale = new Vector3(.005f * sclr, .005f * sclr, .005f * sclr);

            // ensure that intObLinks are visible when collapsed;
            foreach (StraightLink sL in pubMem.intObjLinks)
                if (sL.myLGs.Count > 0)
                    sL.Show(true, true);
        }

        if (anim != null) {
            anim.lerperList.Add(Exploder);
            anim.onCompleteList.Add(ExplodeComplete);
        }
        else {
            Exploder(1f);
            EnableColliders(true);
        }

    }

    void ExplodeComplete() {
        EnableColliders(true);
        if (parentObjGroup.exp == 0)
            foreach (StraightLink sL in pubMem.intObjLinks)
                sL.Show(false, true);

    }

    public void Exploder(float lerp) {
        transform.localPosition = Vector3.Lerp(fromPosition, toPosition, lerp);
        pubMem.UpdateConduitWPs();
    }

    public void SetState(int passState, int passCD) {
        nucleus.StartCoroutine(nucleus.SetState(passState, passCD));
    }

    public void EnableColliders(bool passEnable) {
        collidersOn = passEnable;
        foreach (FunctCont fC in pubMem.functCList)
            fC.ShowAllBounds(passEnable);

        foreach (FunctCont fC in privMem.functCList)
            fC.ShowAllBounds(passEnable);
    }

    public void UpdateAllExtLinkGs() {
        foreach (LinkGroup linkG in extLinkGs)
            if (linkG.gameObject.activeInHierarchy)
                linkG.StartCoroutine(linkG.UpdateLinks());
    }
}
