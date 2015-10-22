using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/* MEMBRANE is a container for Function Containers; 
 * Organizes fC's in patterned arrangement and allows for OBJ to OBJ or mem to mem communication;
 */

public class Membrane : MonoBehaviour {

    // Persistent Objects;
    public OBJ parentObj;
    public List<FunctCont> functionList = new List<FunctCont>(); // array of function containers in membrane;
    public List<Waypoint> perimeterWPs = new List<Waypoint>();
    public List<Waypoint> condWPs = new List<Waypoint>(); // list of WPs used in conduits;
    public List<Waypoint> escWPs = new List<Waypoint>(); // list of WPs used in escape routes;
    public List<CallFunct> callFuncts = new List<CallFunct>(); // list of call functions;
    Main main;

    // State Vars;
    public bool pub = false;
    public int mode; // 0 - locked/ 1 - dynamic/ 2 - exploded;
    public bool allColapse = true;

    // Animation Vars;    
    float[] fanAngles;

    // Calibration Vars;
    int numPerims = 90; // number of perimeter wps;
    float ioDrop = 10f; // distance from mem to IO;
    public float memR = 10f; // current absolute radius of membrane;
    float minR = 40f; // minimum radius from nuc center to membrane;
    float memPad = 30f; // pad between priv and pub membrane;
    float minSpace = 30f; // collapsed chordal distance between functions;
    float defaultMinObjR = 100f; // default minimum radius from program center to objects;

    // INIT Functions;
    void Awake() {
        main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();

        // create perimeter WPs on membrane;
        Waypoint perimWP;
        for (int ii = 0; ii < numPerims; ii++) {
            perimWP = Items.NewWaypoint(false, "PerimWP");
            perimWP.bundleRoutes = true;
            perimWP.transform.parent = transform;
            perimWP.parentMem = this;
            perimWP.transform.localEulerAngles = new Vector3(0f, ii * 360f / numPerims, 0f);
            perimeterWPs.Add(perimWP);
        }
    }

    // ACTION Functions;    
    public void AddFunctCont(FunctCont passFC) {
        functionList.Add(passFC);
        passFC.transform.parent = transform;
        passFC.parentMem = this;
        passFC.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR);
    }

    public void SetState(int passState, int passCD) {
        foreach (FunctCont functC in functionList) {
            functC.SetState(passState, passCD);
        }
    }

    public IEnumerator Fan(int passCD) {
        if (functionList.Count > 0) {
            // Set the membrane radius based on tallest function / find rotation angles of functions based on final position;
            memR = GetLFunctH();
            SetFan1Angles();

            // start centering membrane;
            parentObj.StartCoroutine(parentObj.CenterMem(this, passCD));
            if (!pub) {
                parentObj.pubMem.StartCoroutine(parentObj.pubMem.Fan(passCD)); // fan public membrane if this is private;
            }

            // animate;
            for (int ii = passCD; ii > 1; ii--) {
                Fanner(1f / ii);
                yield return new WaitForFixedUpdate();
            }

            // on complete;
            Fanner(1f);
        }
    }

    public Waypoint AddConduitWP(OBJ refOBJ, bool first) {
        // create a WP as a conduit from this OBJ to another OBJ;
        string labelN = "SYSIO->Conduit"; // conduit is from sysIO to obj;
        if (refOBJ) {
            labelN = "Conduit" + parentObj.name.ToString() + "->" + refOBJ.name.ToString(); // conduit is from obj to obj;
        }
        Waypoint newWP = Items.NewWaypoint(false, labelN);
        newWP.transform.parent = transform;
        newWP.parentMem = this;
        newWP.bundleRoutes = true;
        condWPs.Add(newWP);
        if (refOBJ) {
            newWP.myObj = refOBJ;
        }

        if (first) {
            // create echo WP on other OBJ (only once);
            newWP.pairCond = refOBJ.pubMem.AddConduitWP(parentObj, false);
            newWP.pairCond.pairCond = newWP;
        }

        return newWP;
    }

    // ANIMATION Functions;
    void Fanner(float lerp) {
        // set all functCs and stack functCs to memR and fan angle;
        int count = 0;
        foreach (FunctCont functC in functionList) {
            functC.ioFunct.transform.localPosition = Vector3.Lerp(functC.ioFunct.transform.localPosition, new Vector3(0f, 0f, memR - ioDrop), lerp);
            foreach (FunctCont subFunctC in functC.FunctStack) {
                subFunctC.ioFunct.transform.localPosition = Vector3.Lerp(subFunctC.ioFunct.transform.localPosition, new Vector3(0f, 0f, memR - ioDrop), lerp);
            }
            functC.transform.localRotation = Quaternion.Lerp(functC.transform.localRotation, Quaternion.Euler(new Vector3(0f, fanAngles[count], 0f)), lerp);
            count++;
        }

        // retract parent OBJ;     
        if (parentObj.pubMem.allColapse && parentObj.privMem.allColapse) {
            // Parent OBJ is fully collapsed and can be set to min radius relative to main;
            main.SetObjR();
            parentObj.transform.localPosition = Vector3.Lerp(parentObj.transform.localPosition, new Vector3((main.minObjR) * Mathf.Sin(parentObj.myAlpha), 0f, (main.minObjR) * Mathf.Cos(parentObj.myAlpha)), lerp);
        }
        else {
            // retract parent OBJ to distance of tallest functionC;
            parentObj.transform.localPosition = Vector3.Lerp(parentObj.transform.localPosition, new Vector3((parentObj.pubMem.memR + defaultMinObjR) * Mathf.Sin(parentObj.myAlpha), 0f, (parentObj.pubMem.memR + defaultMinObjR) * Mathf.Cos(parentObj.myAlpha)), lerp);
            main.SetLargestObjR();
        }

        // space perimeter WPs evenly around membrane;
        count = 0;
        foreach (Waypoint wp in perimeterWPs) {
            wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(memR * Mathf.Sin(count * 2f * Mathf.PI / perimeterWPs.Count), 0f, memR * Mathf.Cos(count * 2f * Mathf.PI / perimeterWPs.Count)), lerp));
            wp.transform.LookAt(parentObj.transform);
            wp.transform.Rotate(Vector3.up, 180f);
            count++;
        }

        if (pub) {
            UpdateConduitWPs(lerp); // update conduit to conduit connections as OBJ position is changing;
        }

        // realign escape WPs with their respective functions and relink;
        float alpha;
        float parAng;
        foreach (Waypoint escWP in escWPs) {
            parAng = Mathf.Atan(10f / memR) * 180f / Mathf.PI;
            alpha = (escWP.myFunct.GetIOFunct().parentFunctCont.transform.localEulerAngles.y + parAng) * Mathf.PI / 180f;
            escWP.MoveTo(Vector3.Lerp(escWP.transform.localPosition, new Vector3(memR * Mathf.Sin(alpha), 0f, memR * Mathf.Cos(alpha)), lerp));
            escWP.transform.LookAt(parentObj.transform);
            escWP.transform.Rotate(Vector3.up, 180f);
        }

        // update all routes as position of fC is changing;
        foreach (CallFunct callF in callFuncts) {
            callF.UpdateRoute();
        }

        // update external linkages;
        foreach (Link link in parentObj.extLinks) {
            link.StartCoroutine(link.UpdateLink());
        }

    }

    // REFERENCE Functions;
    void SetFan1Angles() {
        // Set expanded fan angles for animation reference;        
        float[] oldFanAngles = new float[functionList.Count];
        float[] oldRs = new float[functionList.Count];
        fanAngles = new float[functionList.Count];
        FunctCont prevFunct = null;
        int count = 0;
        float minAlpha = Mathf.Atan(minSpace / memR) * 180f / Mathf.PI;
        foreach (FunctCont functC in functionList) {
            // save current position and rotation of functionC's for reference;
            oldFanAngles.SetValue(functC.transform.localEulerAngles.y, count);
            oldRs.SetValue(functC.ioFunct.transform.localPosition.z, count);

            // space fC's at final position and determine if they are colliding with neighbors -> space incrementally;
            functC.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR - functC.ioFunct.returnWP.transform.localPosition.z);
            if (count > 0) {
                functC.transform.rotation = prevFunct.transform.rotation;
                functC.transform.Rotate(Vector3.up * minAlpha);

                // space incrementally;
                int subCount = 0;
                while (Collision2(functC, prevFunct)) {
                    functC.transform.Rotate(Vector3.up * 5f);
                    subCount++;
                    if (subCount > 10) {
                        break; // infinite loop protection;
                    }
                }
                //  functC.transform.Rotate(Vector3.up * 5f);                
            }
            else {
                functC.transform.localRotation = Quaternion.Euler(Vector3.zero);
            }
            fanAngles.SetValue(functC.transform.localEulerAngles.y, count);
            count++;
            prevFunct = functC;
        }

        // reset all rotational positions;
        count = 0;
        foreach (FunctCont functC in functionList) {
            functC.transform.localRotation = Quaternion.Euler(new Vector3(0f, oldFanAngles[count], 0f));
            functC.ioFunct.transform.localPosition = new Vector3(0f, 0f, oldRs[count]);
            count++;
        }
    }

    public void CheckAllCollapse() {
        // determine if all fC's in membrane are currently collapsed;
        allColapse = true;
        foreach (FunctCont fC in functionList) {
            if (fC.exp) {
                allColapse = false;
                return;
            }
        }
    }

    bool Collision(FunctCont functCont1, FunctCont functCont2) {
        // checks OnTriggerEnter... not working -> maybe OnTrigger doesn't fire between frames..;
        foreach (Function funct1 in functCont1.SubFunctList) {
            if (funct1.gameObject.activeInHierarchy && funct1.boundingBox) {
                BoundingBox bb1 = (BoundingBox)funct1.boundingBox.GetComponent<BoundingBox>();
                foreach (Function funct2 in functCont2.SubFunctList) {
                    if (funct2.gameObject.activeInHierarchy && funct2.boundingBox) {
                        BoundingBox bb2 = (BoundingBox)funct2.boundingBox.GetComponent<BoundingBox>();
                        if (bb1.collisionList.Contains(bb2) || bb2.collisionList.Contains(bb1)) {
                            // Debug.Log("colliding");
                            return true;
                        }
                    }
                }
            }
        }
        return false;
    }

    bool Collision2(FunctCont functCont1, FunctCont functCont2) {
        // checks bounds overlap;
        foreach (Function funct1 in functCont1.SubFunctList) {
            if (funct1.boundingBox) {
                if (funct1.boundingBox.gameObject.activeInHierarchy && funct1.boundingBox) {
                    BoundingBox bb1 = (BoundingBox)funct1.boundingBox.GetComponent<BoundingBox>();
                    foreach (Function funct2 in functCont2.SubFunctList) {
                        if (funct2.boundingBox) {
                            if (funct2.boundingBox.gameObject.activeInHierarchy && funct2.boundingBox) {
                                BoundingBox bb2 = (BoundingBox)funct2.boundingBox.GetComponent<BoundingBox>();
                                if (bb1.rend.bounds.Intersects(bb2.rend.bounds)) {
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
        }
        return false;
    }

    float GetLFunctH() {
        // find tallest functionC;
        float largest = minR;
        if (pub) {
            if (parentObj.privMem) {
                largest = parentObj.privMem.memR + memPad; // default min starts at priv mem radius;
            }
        }

        float test;
        foreach (FunctCont functC in functionList) {
            if (functC.exp) {
                test = functC.GetFCH() + minR;
                if (test > largest) {
                    largest = test;
                }
            }
        }
        return largest;

    }

    // UPDATE;
    public int UpdatePerimWP2(Transform passTrans) {
        int closestPerimWPInd = 0;

        int startInd = closestPerimWPInd;
        int count = 1;
        
        float smallD = Mathf.Abs(passTrans.eulerAngles.y - perimeterWPs[closestPerimWPInd].transform.rotation.eulerAngles.y);
        int nextWP = NextPerim(startInd + count);
        while (Mathf.Abs(perimeterWPs[nextWP].transform.eulerAngles.y- passTrans.eulerAngles.y) < smallD) {
            smallD = Mathf.Abs(perimeterWPs[nextWP].transform.eulerAngles.y - passTrans.eulerAngles.y);
            count++;
            nextWP = NextPerim(startInd + count);
            closestPerimWPInd = nextWP;
        }

        count = -1;
        nextWP = NextPerim(startInd + count);
        while (Mathf.Abs(perimeterWPs[nextWP].transform.eulerAngles.y - passTrans.eulerAngles.y) < smallD) {
            smallD = Mathf.Abs(perimeterWPs[nextWP].transform.eulerAngles.y - passTrans.eulerAngles.y);
            count--;
            nextWP = NextPerim(startInd + count);
            closestPerimWPInd = nextWP;
        }

        /*
        if (passTrans.GetComponent<Waypoint>()) {
             passTrans.GetComponent<Waypoint>().closestPerimWPInd = closestPerimWPInd;
        }
        else {
             passTrans.GetComponent<FunctCont>().ioFunct.closestPerimWPInd = closestPerimWPInd;
        }
        */
        return closestPerimWPInd;

    }

    public int UpdatePerimWP(Transform passTrans) {
        // determine closest perimeter WP to passWP/ioFunct;
        int closestPerimWPInd = 0;
        Transform testTrans;
        if (passTrans.GetComponent<Waypoint>()) {
            closestPerimWPInd = passTrans.GetComponent<Waypoint>().closestPerimWPInd;
            testTrans = passTrans;
        }
        else {
            closestPerimWPInd = passTrans.GetComponent<FunctCont>().ioFunct.closestPerimWPInd;
            testTrans = passTrans.GetComponent<FunctCont>().ioFunct.transform;
        }

        int startInd = closestPerimWPInd;
        int count = 1;

        float smallD = Vector3.Distance(testTrans.position, perimeterWPs[closestPerimWPInd].transform.position);
        int nextWP = NextPerim(startInd + count);
        while (Vector3.Distance(perimeterWPs[nextWP].transform.position, testTrans.position) < smallD) {
            smallD = Vector3.Distance(perimeterWPs[nextWP].transform.position, testTrans.position);
            count++;
            nextWP = NextPerim(startInd + count);
            closestPerimWPInd = nextWP;
        }

        count = -1;
        nextWP = NextPerim(startInd + count);
        while (Vector3.Distance(perimeterWPs[nextWP].transform.position, testTrans.position) < smallD) {
            smallD = Vector3.Distance(perimeterWPs[nextWP].transform.position, testTrans.position);
            count--;
            nextWP = NextPerim(startInd + count);
            closestPerimWPInd = nextWP;
        }

        /*
        if (passTrans.GetComponent<Waypoint>()) {
             passTrans.GetComponent<Waypoint>().closestPerimWPInd = closestPerimWPInd;
        }
        else {
             passTrans.GetComponent<FunctCont>().ioFunct.closestPerimWPInd = closestPerimWPInd;
        }
        */
        return closestPerimWPInd;
    }

    int NextPerim(int passInd) {
        if (passInd >= numPerims) {
            return passInd - numPerims;
        }
        else if (passInd < 0) {
            return passInd + numPerims;
        }
        return passInd;
    }

    void UpdateConduitWPs(float lerp) {
        // center all conduit WPs between two OBJs and space at memR;
        float d;
        foreach (Waypoint condWP in condWPs) {
            if (condWP.myObj) {
                // OBJ to OBJ link;
                UpdateConduitWP(condWP, lerp);
                condWP.pairCond.parentMem.UpdateConduitWP(condWP.pairCond, lerp);
            }
            else {
                // SYSIO Link;
                CallFunct sysIO = (CallFunct)GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>().sysIO;
                d = memR / Vector3.Distance(transform.position, sysIO.transform.position);
                Vector3 sysIOCondpos = Vector3.Lerp(condWP.transform.position, Vector3.Lerp(parentObj.transform.position, sysIO.transform.position, d), lerp);
                condWP.transform.position = new Vector3(sysIOCondpos.x, parentObj.transform.position.y, sysIOCondpos.z);
            }
            condWP.transform.LookAt(parentObj.transform);
            condWP.transform.Rotate(Vector3.up, 180f);
        }
    }

    public void UpdateConduitWP(Waypoint condWP, float lerp) {
        // center pass conduitWP on line between centers of two OBJs and lerp to parent OBJ public mem radius;
        float d = memR / Vector3.Distance(parentObj.transform.position, condWP.myObj.transform.position);
        condWP.transform.position = Vector3.Lerp(condWP.transform.position, Vector3.Lerp(parentObj.transform.position, condWP.myObj.transform.position, d), lerp);
    }

}
