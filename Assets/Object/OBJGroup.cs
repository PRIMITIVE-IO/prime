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
    int mode = 0; // fan pattern;

    // INIT Functions;
    void Awake() {
        centerWP = Items.NewWaypoint(false, "centerWP", false);
        centerWP.transform.SetParent(transform, false);
        centerWP.Show(true, false, false);

        BoxCollider boxCol = Items.AddBoxCollider(centerWP.point.gameObject);
        boxCol.size = new Vector3(6f, 1f, 6f);
    }

    public Vector3 openPosition;
    public Vector3 closedPosition = Vector3.zero;

    public void Init() {
        // Sort all functions - eventually;
        // Sort(program);

        // Add to membranes;
        foreach (OBJ obj in OBJarr) {
            foreach (FunctCont fC2 in obj.pubMem.functCList)
                obj.pubMem.AddFunctCont(fC2);
            foreach (FunctCont fC2 in obj.privMem.functCList)
                obj.privMem.AddFunctCont(fC2);
        }

        foreach (OBJ obj in OBJarr) {
            obj.privMem.memR = obj.privMem.GetLFunctH();
            obj.pubMem.memR = obj.pubMem.GetLFunctH();
        }

        // Clean up layout;
        StartCoroutine(Fan(0, 0));
        SetObjR();
        foreach (OBJ obj in OBJarr)
            obj.transform.localPosition = new Vector3(minObjR * Mathf.Sin(obj.myAlpha), 0f, minObjR * Mathf.Cos(obj.myAlpha));

        // generate all inter-object WPs and links;
        OBJ tempObj;
        for (int ii = 0; ii < OBJarr.Count; ii++) {
            tempObj = OBJarr[ii];
            tempObj.pubMem.AddCenterWP();
            for (int jj = ii + 1; jj < OBJarr.Count; jj++)
                tempObj.pubMem.AddIntObjWPLink(OBJarr[jj], true);
        }

        // create link membranes;
        // Add to membranes;
        foreach (OBJ testObj in OBJarr)
            foreach (Waypoint wp in testObj.pubMem.intObWPs)
                testObj.pubMem.AddEscWP(wp);

        // Link all calls and IOs / fan membranes;
        // initial fan;
        foreach (OBJ obj in OBJarr) {
            obj.privMem.Explode(true, 0, false);
            obj.pubMem.Explode(true, 0, false);
            obj.nucleus.StartCoroutine(obj.nucleus.Explode(true, 0));
        }

        // second fan...smth is wrong because intObjCondWPs whose rotations are negative are not going to final position;
        // this causes a problem with the memSort function and then messes up linkgroup routes;
        foreach (OBJ obj in OBJarr) {
            obj.privMem.Explode(true,0, false);
            obj.pubMem.Explode(true, 0, false);
        }

        // determine spacing of objects and initial position of camera;
        SetLargestObjR();

        // make sure that all escTipWPs have been set to closed position;
        foreach (OBJ obj in OBJarr) {
            foreach (FunctCont fC in obj.privMem.functCList)
                fC.Explode(false, false, 0, false);
            foreach (FunctCont fC in obj.pubMem.functCList)
                fC.Explode(false, false, 0, false);
        }

    }

    // ACTION Functions;
    public void AllExplode(int passExp, int passCD, bool animate) {
        exp = passExp;

        // disable colliders while in motion / begin each object explode/collapse anim;
        foreach (OBJ obj in OBJarr) {
            obj.EnableColliders(false);
            if (passExp == 2 && animate)
                obj.Explode(true, passCD, animate);
            else if (animate)
                obj.Explode(false, passCD, animate);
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

    public void AllCollapse(bool collapse) {
        // collapse/explode all FCs;
        bool allCollapse = AllCollapsed();
        if (allCollapse != collapse) {
            foreach (OBJ obj in OBJarr) {
                foreach (FunctCont fC in obj.pubMem.functCList)
                    fC.Explode(!collapse, true, Settings.countDown, false);
                foreach (FunctCont fC in obj.privMem.functCList)
                    fC.Explode(!collapse, true, Settings.countDown, false);
            }
        }
    }

    // ANIMATION Functions;
    IEnumerator Fan(int passState, int passCD) {
        // 0 - fan all objects evenly in a circle;
        mode = passState;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Fanner(1f / ii);
            yield return null;
        }

        // on complete;
        Fanner(1f);
    }

    void Fanner(float lerp) {
        if (mode == 0) {
            // Space OBJs evenly in circle;
            float alpha;
            int count = 0;
            foreach (OBJ obj in OBJarr) {
                alpha = (float)(count) / (float)(OBJarr.Count) * 360f;
                obj.myAlpha = alpha * Mathf.PI / 180f;
                obj.transform.rotation = Quaternion.Euler(new Vector3(0f, Mathf.Lerp(obj.transform.rotation.eulerAngles.y, alpha + 180f, lerp), 0f));
                count++;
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
                testR = obj.pubMem.memR + objRPad;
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
