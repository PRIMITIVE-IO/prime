using UnityEngine;
using UnityEngine.UI;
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
    public Text label;
    public List<OBJ> ObjStack = new List<OBJ>(); // list of cloned objs;
    public List<LinkGroup> extLinkGs = new List<LinkGroup>();

    // Animation Vars;
    public float myAlpha; // current obj rotation relative to main fan;

    bool collidersOn = true;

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
        pubMem.InitMemLink1();

        GameObject inMemGO = new GameObject();
        inMemGO.tag = "MEMBRANE";
        inMemGO.name = "PrivateMembrane";
        inMemGO.transform.parent = transform;
        privMem = inMemGO.AddComponent<Membrane>();
        privMem.parentObj = this;
        privMem.InitMemLink1();
        privMem.LinkPrivPub();

        //create nucleus;
        GameObject newNuc = new GameObject();
        newNuc.tag = "NUCLEUS";
        newNuc.name = newNuc.tag;
        newNuc.transform.parent = transform;
        nucleus = newNuc.AddComponent<Nucleus>();
        nucleus.parentObj = this;

        // create label;
        label = Items.NewText(name, true, 80, TextAnchor.MiddleLeft);
        label.transform.SetParent(transform, false);
        label.transform.Rotate(Vector3.forward * -90f);
    }

    void Start() {
        StartCoroutine(CenterMem(pubMem, 0));
        StartCoroutine(CenterMem(privMem, 0));
    }

    public void LoadFunctionsFromAST(List<FunctionDeclSemanticController> functions) {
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

            newFC.Explode(false, true, 0, false, false);

            //doesn't work correctly.
            //functCont.Comb();

        }
    }

    public void LoadNucleusFromAST(List<ValDeclSemanticController> vals) {
        foreach (ValDeclSemanticController v in vals)
            nucleus.AddData(v);

    }

    // ACTION Functions;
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
    void Centerer(Membrane passMem, float lerp) {
        // find extreme angle - divide in half and center membrane;
        float centAng = CenterAng(passMem);
        passMem.transform.localRotation = Quaternion.Lerp(passMem.transform.localRotation, Quaternion.Euler(new Vector3(0f, -centAng, 0f)), lerp);

    }

    float CenterAng(Membrane passMem) {
        float testAng = 0f;
        foreach (FunctCont fC in passMem.functCList)
            if (fC.transform.localEulerAngles.y > testAng)
                testAng = fC.transform.localEulerAngles.y;

        return testAng * .5f;
    }

    public void UpdateAllExtLinkGs() {
        foreach (LinkGroup linkG in extLinkGs)
            linkG.StartCoroutine(linkG.UpdateLinks());
    }
}
