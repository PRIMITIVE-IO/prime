using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class OBJGroup : MonoBehaviour {

    // Persistent Objects;
    public Waypoint centerWP;
    public List<OBJ> OBJarr = new List<OBJ>(); // array of all objects;    
    public StraightLink centerLink;

    // Calibration Vars;
    public float minObjR = 60f * Settings.globalScale;
    public float minCollapsedObjR = 30f * Settings.globalScale;
    float objRPad = 60f * Settings.globalScale;
    public float bigH = 0f;
    public float aveZ;
    public float defaultMinObjR = 100f * Settings.globalScale; // default minimum radius from program center to objects;

    // State Vars;
    public int exp = 0;

    // Animation Vars;
    public Vector3 openPosition;
    public Vector3 closedPosition = Vector3.zero;

    // INIT Functions;
    void Awake() {
        centerWP = Items.NewWaypoint(false, "centerWP", false);
        centerWP.transform.SetParent(transform, false);
        centerWP.Show(true, false, false);

        BoxCollider boxCol = Items.AddBoxCollider(centerWP.point.gameObject);
        boxCol.size = new Vector3(6f, 1f, 6f);
    }

    public void Init() {
        // Sort all functions .. eventually;
        // Sort(program);

        // set max memRs for priv and public membranes for objR to be determined;
        foreach (OBJ obj in OBJarr) {
            obj.privMem.toMemR = obj.privMem.GetLFunctH();
            obj.pubMem.toMemR = obj.pubMem.GetLFunctH();
        }

        // Clean up layout;
        Fan();
        SetObjR();
        foreach (OBJ obj in OBJarr) {
            obj.toPosition = new Vector3(-minObjR * Mathf.Sin(obj.transform.localEulerAngles.y * Mathf.PI / 180f), 0f, -minObjR * Mathf.Cos(obj.transform.localEulerAngles.y * Mathf.PI / 180f));
            obj.Retractor(1f);

        }

        // generate all inter-object WPs and links;
        OBJ tempObj;
        for (int ii = 0; ii < OBJarr.Count; ii++) {
            tempObj = OBJarr[ii];
            tempObj.pubMem.AddCenterWP();
            for (int jj = ii + 1; jj < OBJarr.Count; jj++)
                tempObj.pubMem.AddIntObjWPLink(OBJarr[jj], true);
        }

        // Add WPs to membranes;
        foreach (OBJ testObj in OBJarr)
            foreach (Waypoint wp in testObj.pubMem.intObWPs)
                testObj.pubMem.AddEscWP(wp);

        // initial fan;
        foreach (OBJ obj in OBJarr)
            obj.Explode(true, null);

        // determine spacing of objects and initial position of camera;
        SetLargestObjR();

    }

    // ACTION Functions;
    void Fan() {
        // Space OBJs evenly in circle;
        for (int ii = 0; ii < OBJarr.Count; ii++)
            OBJarr[ii].transform.localRotation = Quaternion.AngleAxis((float)(ii) / (float)(OBJarr.Count) * 360f + 180f, transform.up);
    }

    public void Retract(OBJ passObj, Animation passAnim) {
        passObj.EnableColliders(false);
        passObj.fromPosition = passObj.transform.localPosition;

        // retract parent OBJ;     
        if (passObj.exp) {
            if (passObj.pubMem.AllCollapsed() && passObj.privMem.AllCollapsed()) {
                // Parent OBJ is fully collapsed and can be set to min radius relative to main;
                SetObjR();
                passObj.toPosition = new Vector3(-minObjR * Mathf.Sin(passObj.transform.localEulerAngles.y * Mathf.PI / 180f), 0f, -minObjR * Mathf.Cos(passObj.transform.localEulerAngles.y * Mathf.PI / 180f));
            }
            else {
                // retract parent OBJ to distance of tallest functionC;
                passObj.toPosition = new Vector3(-(passObj.pubMem.toMemR + defaultMinObjR) * Mathf.Sin(passObj.transform.localEulerAngles.y * Mathf.PI / 180f), 0f, -(passObj.pubMem.toMemR + defaultMinObjR) * Mathf.Cos(passObj.transform.localEulerAngles.y * Mathf.PI / 180f));
                SetLargestObjR();
            }
        }
        else
            passObj.toPosition = new Vector3(-exp * minCollapsedObjR * Mathf.Sin(passObj.transform.localEulerAngles.y * Mathf.PI / 180f), 0f, -exp * minCollapsedObjR * Mathf.Cos(passObj.transform.localEulerAngles.y * Mathf.PI / 180f));

        if (passAnim != null) {
            passAnim.lerperList.Add(passObj.Retractor);
            passAnim.onCompleteList.Add(passObj.RetractComplete);
        }
        else {
            passObj.Retractor(1f);
            passObj.RetractComplete();
        }

    }

    public void AllExplode(int passExp, Animation anim) {
        exp = passExp;
        bool exp2 = false;
        if (exp == 2)
            exp2 = true;

        // begin each object explode/collapse anim;
        foreach (OBJ obj in OBJarr) {
            obj.Explode(exp2, anim);
            Retract(obj, anim);
        }

        // ensure that intObLinks remain active;
        foreach (OBJ obj in OBJarr)
            foreach (StraightLink sL in obj.pubMem.intObjLinks)
                if (sL.myLGs.Count > 0)
                    sL.Show(true, true);

        centerLink.Show(true, true);

    }

    public void Show(bool passShow) {
        foreach (OBJ obj in OBJarr)
            obj.gameObject.SetActive(passShow);

        centerWP.point.GetComponent<BoxCollider>().enabled = passShow;
    }

    public void AllCollapse(bool collapse, Animation anim) {
        // collapse/explode all FCs;
        bool allCollapse = AllCollapsed();
        if (allCollapse != collapse) {
            foreach (OBJ obj in OBJarr) {
                foreach (FunctCont fC in obj.pubMem.functCList)
                    fC.Explode(!collapse, true, false, anim);
                foreach (FunctCont fC in obj.privMem.functCList)
                    fC.Explode(!collapse, true, false, anim);
            }
        }
    }

    // REFERENCE Functions;
    public bool AllCollapsed() {
        // all FCs are collapsed?;
        bool allCollapse = true;
        foreach (OBJ obj in OBJarr) {
            if (!obj.pubMem.AllCollapsed())
                allCollapse = false;
            if (!obj.privMem.AllCollapsed())
                allCollapse = false;
        }
        return allCollapse;
    }

    public void SetObjR() {
        // look through all collapsed objects and determine if default min radius is priv || priv + pub;
        float testR;
        foreach (OBJ obj in OBJarr) {
            if (obj.exp && obj.pubMem.AllCollapsed() && obj.privMem.AllCollapsed()) {
                testR = obj.pubMem.toMemR + objRPad;
                if (testR > minObjR)
                    minObjR = testR;
            }
        }
    }

    public void SetLargestObjR() {
        // find Obj that is retracted the farthest out and set overhead cam to encompass;
        float largestZ = 0f;
        float smallestZ = 0f;

        foreach (OBJ obj in OBJarr) {
            if (obj.transform.localPosition.z > largestZ)
                largestZ = obj.transform.localPosition.z;
            if (obj.transform.localPosition.z < smallestZ)
                smallestZ = obj.transform.localPosition.z;
        }

        bigH = largestZ + Mathf.Abs(smallestZ);
        aveZ = smallestZ + bigH * .5f;

    }

    void Sort(ProgramSemanticController psc) {
        // move pseudo-public functions to priv mem;
        /*
        bool switchMem;
        FunctCont fC;
        foreach (OBJ testObj in OBJarr) {
            for (int ii = 0; ii < testObj.pubMem.functCList.Count; ii++) {
                fC = testObj.pubMem.functCList[ii];
                switchMem = PseudoPublic(testObj, fC, psc);
                if (switchMem) {
                    testObj.pubMem.functCList.Remove(fC);
                    testObj.privMem.functCList.Add(fC);
                    ii--;
                }
            }
        }
        */

        // assign connectivity score;
        foreach (OBJ testObj in OBJarr) {
            testObj.pubMem.Sort(psc);
            testObj.privMem.Sort(psc);
        }

        List<FunctCont> masterList;
        foreach (OBJ testObj in OBJarr) {
            masterList = new List<FunctCont>();
            foreach (FunctCont fC3 in testObj.pubMem.functCList)
                masterList.Add(fC3);
            BubbleSort(ref masterList);

            // finish this;

        }

    }

    void BubbleSort(ref List<FunctCont> passList) {
        FunctCont test1;
        FunctCont test2;
        for (int ii = 0; ii < passList.Count - 1; ii++) {
            test1 = passList[ii];
            test2 = passList[ii + 1];
            if (test1.conScore < test2.conScore) {
                passList[ii] = test2;
                passList[ii + 1] = test1;
                ii = -1;
            }
        }
    }

    /*
   bool PseudoPublic(OBJ testObj, FunctCont fC, ProgramSemanticController psc) {
       CallFunct caller;
       FunctCont receiverIO;
       bool switchMem = true;
       foreach (var dependency in psc.MainFunction.Deps) {
           caller = dependency.Key.GetComponent<CallFunct>();
           receiverIO = dependency.Value.GetComponent<FunctCont>();
           if (receiverIO == fC) {
               switchMem = false;
               break;
           }
       }

       if (switchMem)
           foreach (ObjectSemanticController obj in psc.Objects) {
               if (!switchMem)
                   break;

               if (obj.GetComponent<OBJ>() != testObj)
                   foreach (FunctionDeclSemanticController fsc in obj.Functions) {
                       if (!switchMem)
                           break;

                       foreach (var dependency in fsc.Deps) {
                           caller = dependency.Key.GetComponent<CallFunct>();
                           receiverIO = dependency.Value.GetComponent<FunctCont>();
                           if (receiverIO == fC) {
                               switchMem = false;
                               break;
                           }
                       }
                   }
           }

       return switchMem;
   }
       */

}
