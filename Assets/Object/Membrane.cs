using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/* MEMBRANE is a container for Function Containers; 
 * Organizes fC's in patterned arrangement and allows for OBJ to OBJ or mem to mem communication;
 */

public class Membrane : MonoBehaviour
{

    // Persistent Objects;
    public OBJ parentObj;
    public List<FunctCont> functCList = new List<FunctCont>(); // array of function containers in membrane;
    public List<Waypoint> condWPs = new List<Waypoint>(); // list of WPs used in conduits;
    public List<Waypoint> escWPs = new List<Waypoint>(); // list of WPs used in escape routes;
    public List<CallFunct> callFuncts = new List<CallFunct>(); // list of call functions;
    Main main;

    // State Vars;
    public bool pub = false;
    public int mode; // 0 - locked/ 1 - dynamic/ 2 - exploded;

    // Animation Vars;    
    float[] fanAngles;

    // Calibration Vars;
    float ioDrop = 15f; // distance from mem to IO;
    public float memR = 10f; // current absolute radius of membrane;
    float minR = 50f; // minimum radius from nuc center to membrane;
    float memPad = 50f; // pad between priv and pub membrane;
    float minSpace = 30f; // collapsed chordal distance between functions;
    float defaultMinObjR = 100f; // default minimum radius from program center to objects;

    // INIT Functions;
    void Awake()
    {
        main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
    }

    // ACTION Functions;    
    public void AddFunctCont(FunctCont passFC)
    {
        functCList.Add(passFC);
        passFC.transform.parent = transform;
        passFC.parentMem = this;
        passFC.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR);
    }

    public void SetState(int passState, int passCD)
    {
        foreach (FunctCont functC in functCList)
        {
            functC.SetState(passState, passCD);
        }
    }

    public IEnumerator Fan(int passCD)
    {
        if (functCList.Count > 0)
        {
            // Set the membrane radius based on tallest function / find rotation angles of functions based on final position;
            memR = GetLFunctH();
            SetFan1Angles();
            // start centering membrane;
            parentObj.StartCoroutine(parentObj.CenterMem(this, passCD));
            if (!pub)
            {
                parentObj.pubMem.StartCoroutine(parentObj.pubMem.Fan(passCD)); // fan public membrane if this is private;
            }

            // animate;
            for (int ii = passCD; ii > 1; ii--)
            {
                Fanner(1f / ii);
                yield return new WaitForFixedUpdate();
            }

            // on complete;
            Fanner(1f);
            main.SetLargestObjR();
        }
    }

    public Waypoint AddConduitWP(OBJ refOBJ, bool first)
    {
        // create a WP as a conduit from this OBJ to another OBJ;
        string labelN = "SYSIO->Conduit"; // conduit is from sysIO to obj;
        if (refOBJ)
        {
            labelN = "Conduit" + parentObj.name.ToString() + "->" + refOBJ.name.ToString(); // conduit is from obj to obj;
        }
        Waypoint newWP = Items.NewWaypoint(false, labelN);
        newWP.transform.parent = transform;
        newWP.parentMem = this;
        newWP.bundleRoutes = true;
        condWPs.Add(newWP);
        newWP.centObj = parentObj;
        if (refOBJ)
        {
            newWP.myObj = refOBJ;
        }

        if (first)
        {
            // create echo WP on other OBJ (only once);
            newWP.pairCond = refOBJ.pubMem.AddConduitWP(parentObj, false);
            newWP.pairCond.pairCond = newWP;
        }

        return newWP;
    }

    // ANIMATION Functions;
    void Fanner(float lerp)
    {
        // set all functCs and stack functCs to memR and fan angle;
        int count = 0;
        foreach (FunctCont functC in functCList)
        {
            functC.ioFunct.transform.localPosition = Vector3.Lerp(functC.ioFunct.transform.localPosition, new Vector3(0f, 0f, memR - ioDrop), lerp);
            foreach (FunctCont subFunctC in functC.functCStack)
            {
                subFunctC.ioFunct.transform.localPosition = Vector3.Lerp(subFunctC.ioFunct.transform.localPosition, new Vector3(0f, 0f, memR - ioDrop), lerp);
            }
            functC.transform.localRotation = Quaternion.Lerp(functC.transform.localRotation, Quaternion.Euler(new Vector3(0f, fanAngles[count], 0f)), lerp);
            count++;
        }

        // retract parent OBJ;     
        if (parentObj.pubMem.AllCollapse() && parentObj.privMem.AllCollapse())
        {
            // Parent OBJ is fully collapsed and can be set to min radius relative to main;
            main.SetObjR();
            parentObj.transform.localPosition = Vector3.Lerp(parentObj.transform.localPosition, new Vector3((main.minObjR) * Mathf.Sin(parentObj.myAlpha), 0f, (main.minObjR) * Mathf.Cos(parentObj.myAlpha)), lerp);
        }
        else
        {
            // retract parent OBJ to distance of tallest functionC;
            parentObj.transform.localPosition = Vector3.Lerp(parentObj.transform.localPosition, new Vector3((parentObj.pubMem.memR + defaultMinObjR) * Mathf.Sin(parentObj.myAlpha), 0f, (parentObj.pubMem.memR + defaultMinObjR) * Mathf.Cos(parentObj.myAlpha)), lerp);
            main.SetLargestObjR();
        }

        if (pub)
        {
            UpdateConduitWPs(lerp); // update conduit to conduit connections as OBJ position is changing;
        }

        // realign escape WPs to be parallel with their respective functions;
        float alpha;
        float parAng;
        foreach (Waypoint escWP in escWPs)
        {
            if (escWP.escUp)
            {
                // find the parallel angle of the parent callF's side routingWP -> place WP directly above side routingWP;
                parAng = Mathf.Atan(escWP.myCall.GetIOFunct().transform.InverseTransformPoint(escWP.myCall.routingWPs[1].transform.position).x / memR) * 180f / Mathf.PI;
                if (this == escWP.myCall.GetIOFunct().parentFunctCont.parentMem)
                {
                    // esc and parent are on same mem -> adjust to current angle of parentFC ->
                    alpha = (escWP.myCall.GetIOFunct().parentFunctCont.parentFC.transform.localEulerAngles.y + parAng) * Mathf.PI / 180f;
                }
                else
                {
                    // esc is on pub and parent is on priv -> factor in angle diff between membranes;
                    float memDiff = this.transform.eulerAngles.y - escWP.myCall.GetIOFunct().parentFunctCont.parentMem.transform.eulerAngles.y;
                    alpha = (escWP.myCall.GetIOFunct().parentFunctCont.parentFC.transform.localEulerAngles.y + parAng - memDiff) * Mathf.PI / 180f;
                }
                escWP.MoveTo(Vector3.Lerp(escWP.transform.localPosition, new Vector3(memR * Mathf.Sin(alpha), 0f, memR * Mathf.Cos(alpha)), lerp));
            }
            else
            {
                // drop wp straigt down to lower mem;                
                escWP.MoveToPos(Vector3.Lerp(escWP.transform.position, Vector3.Lerp(parentObj.transform.position, escWP.myCall.transform.position, memR / Vector3.Distance(parentObj.transform.position, escWP.myCall.transform.position)), lerp));
            }

            escWP.myCall.UpdateRouteEnd(true);
        }

        // update external linkages;
        //Main m = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        //m.LC.UpdateLinks();
        foreach (LinkContainer link in parentObj.extLinks)
        {
            if (link.gameObject.activeInHierarchy)
            {
                link.StartCoroutine(link.UpdateLink());
            }
        }

    }

    // REFERENCE Functions;
    void SetFan1Angles()
    {
        // Set expanded fan angles for animation reference;        
        float[] oldFanAngles = new float[functCList.Count];
        float[] oldRs = new float[functCList.Count];
        fanAngles = new float[functCList.Count];
        FunctCont prevFunct = null;
        int count = 0;
        float minAlpha = Mathf.Atan(minSpace / memR) * 180f / Mathf.PI;

        // probably should fully explode...duh;
        foreach (FunctCont fC in functCList)
        {
            fC.PauseExplode();
            fC.Explode(fC.exp, false, 0, false, true);
        }


        foreach (FunctCont functC in functCList)
        {
            // save current position and rotation of functionC's for reference;
            oldFanAngles.SetValue(functC.transform.localEulerAngles.y, count);
            oldRs.SetValue(functC.ioFunct.transform.localPosition.z, count);

            // space fC's at final position and determine if they are colliding with neighbors -> space incrementally;
            functC.ioFunct.transform.localPosition = new Vector3(0f, 0f, memR - ioDrop);

            if (count > 0)
            {
                functC.transform.rotation = prevFunct.transform.rotation;
                functC.transform.Rotate(Vector3.up * minAlpha);

                // space incrementally;
                int subCount = 0;
                while (Collision2(functC, prevFunct))
                {
                    functC.transform.Rotate(Vector3.up * 5f);
                    subCount++;
                    if (subCount > 10)
                    {
                        break; // infinite loop protection;
                    }
                }
                //  functC.transform.Rotate(Vector3.up * 5f);                
            }
            else
            {
                functC.transform.localRotation = Quaternion.Euler(Vector3.zero);
            }
            fanAngles.SetValue(functC.transform.localEulerAngles.y, count);
            count++;
            prevFunct = functC;
        }

        foreach (FunctCont fC in functCList)
        {
            fC.ResumeExplode();
        }

        // reset all rotational positions;
        count = 0;
        foreach (FunctCont functC in functCList)
        {
            functC.transform.localRotation = Quaternion.Euler(new Vector3(0f, oldFanAngles[count], 0f));
            functC.ioFunct.transform.localPosition = new Vector3(0f, 0f, oldRs[count]);
            count++;
        }
    }

    public bool AllCollapse()
    {
        // determine if all fC's in membrane are currently collapsed;
        foreach (FunctCont fC in functCList)
        {
            if (fC.exp)
            {
                return false;
            }
        }
        return true;
    }

    bool Collision(FunctCont functCont1, FunctCont functCont2)
    {
        // checks OnTriggerEnter... not working -> maybe OnTrigger doesn't fire between frames..;
        foreach (Function funct1 in functCont1.monadList)
        {
            if (funct1.gameObject.activeInHierarchy && funct1.boundingBox)
            {
                BoundingBox bb1 = (BoundingBox)funct1.boundingBox.GetComponent<BoundingBox>();
                foreach (Function funct2 in functCont2.monadList)
                {
                    if (funct2.gameObject.activeInHierarchy && funct2.boundingBox)
                    {
                        BoundingBox bb2 = (BoundingBox)funct2.boundingBox.GetComponent<BoundingBox>();
                        if (bb1.collisionList.Contains(bb2) || bb2.collisionList.Contains(bb1))
                        {
                            // Debug.Log("colliding");
                            return true;
                        }
                    }
                }
            }
        }
        return false;
    }

    bool Collision2(FunctCont functCont1, FunctCont functCont2)
    {
        // checks bounds overlap;
        foreach (Function funct1 in functCont1.monadList)
        {
            if (funct1.boundingBox)
            {
                if (funct1.boundingBox.gameObject.activeInHierarchy && funct1.boundingBox)
                {
                    BoundingBox bb1 = (BoundingBox)funct1.boundingBox.GetComponent<BoundingBox>();
                    foreach (Monad funct2 in functCont2.monadList)
                    {
                        if (funct2.boundingBox)
                        {
                            if (funct2.boundingBox.gameObject.activeInHierarchy && funct2.boundingBox)
                            {
                                BoundingBox bb2 = (BoundingBox)funct2.boundingBox.GetComponent<BoundingBox>();
                                if (bb1.rend.bounds.Intersects(bb2.rend.bounds))
                                {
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

    float GetLFunctH()
    {
        // find tallest functionC;
        if (!pub && functCList.Count == 0)
        {
            return minR - memPad; // return minR with memPad cancelled out as result of pubMem inquiry about empty privMem;
        }

        if (pub && parentObj.privMem)
        {
            minR = parentObj.privMem.GetLFunctH() + memPad; // default pubMin starts at priv mem radius;            
        }
        float largest = minR;

        float test;
        foreach (FunctCont functC in functCList)
        {
            if (functC.exp)
            {
                test = functC.GetFCH() + minR;
                if (test > largest)
                {
                    largest = test;
                }
            }
        }

        return largest;

    }

    void UpdateConduitWPs(float lerp)
    {
        // center all conduit WPs between two OBJs and space at memR;
        float d;
        foreach (Waypoint condWP in condWPs)
        {
            if (condWP.myObj)
            {
                // OBJ to OBJ link;
                UpdateConduitWP(condWP, lerp);
                condWP.pairCond.parentMem.UpdateConduitWP(condWP.pairCond, lerp);
            }
            else
            {
                // SYSIO LinkContainer;
                FunctCont sysIO = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>().sysIO;
                d = memR / Vector3.Distance(transform.position, sysIO.transform.position);
                Vector3 sysIOCondpos = Vector3.Lerp(condWP.transform.position, Vector3.Lerp(parentObj.transform.position, sysIO.transform.position, d), lerp);
                condWP.transform.position = new Vector3(sysIOCondpos.x, parentObj.transform.position.y, sysIOCondpos.z);
                foreach (Monad m in sysIO.monadList)
                {
                    if (m is CallFunct)
                        ((CallFunct)m).UpdateRouteEnd(true);
                }
                
            }
        }
    }

    public void UpdateConduitWP(Waypoint condWP, float lerp)
    {
        // center pass conduitWP on line between centers of two OBJs and lerp to parent OBJ public mem radius;
        float d = memR / Vector3.Distance(parentObj.transform.position, condWP.myObj.transform.position);
        condWP.transform.position = Vector3.Lerp(condWP.transform.position, Vector3.Lerp(parentObj.transform.position, condWP.myObj.transform.position, d), lerp);
    }


}