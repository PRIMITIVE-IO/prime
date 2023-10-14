using System.Collections;
using System.Collections.Generic;
using Function;
using Items;
using Links;
using UnityEngine;

/* OBJECT: Object that contains two Membranes for function interaction and a Nucleus for data storage.
 * Modeled after Eukaryotic cell ((o))
 * Cloned Objects stack on one another to simulate base and iterations of OOP objects;
 */

namespace Object
{
    public class ObjectGC : GraphicalController
    {
        // Persistent Objects;
        // Internal;
        public ObjectSC osc;
        public Membrane pubMem;
        public Membrane privMem;
        public Nucleus nucleus;
        public TextBox label;
        Waypoint anchorWP;

        // External;
        public List<LinkGroup> extLinkGs = new();
        public List<ObjectGC> extObjs = new();

        // Clones;
        public List<ObjectGC> ObjStack = new(); // list of cloned objs;

        // State Vars;
        public bool exp = true;
        bool collidersOn = true;
        public bool mounted;
        public int uniqueScore;
        public int mode = 1; // 0 - even / 1 - directed;

        public Vector3 fromPosition;
        public Vector3 toPosition;

        // Calibration Vars;
        public float minObjR = 60f * Settings.globalScale;
        public float minCollapsedObjR = 30f * Settings.globalScale;
        float objRPad = 60f * Settings.globalScale;
        public float bigH;
        public float aveZ;
        public float defaultMinObjR = 100f * Settings.globalScale; // default minimum radius from program center to objects;

        // INIT Functions;
        void Awake()
        {
            anchorWP = Items.Items.NewWaypoint(false, "anchorWP", false);
            anchorWP.transform.SetParent(transform, false);
            anchorWP.DrawPoint();
            anchorWP.Show(true, false);

            BoxCollider boxCol = Items.Items.AddBoxCollider(gameObject);
            boxCol.size = new Vector3(Settings.globalScale * 5f, Settings.globalScale * 2f, Settings.globalScale * 5f);
        }

        public void BuildPublicObject()
        {
            built = true;

            // build pub mem;
            pubMem.BuildMem();

            // create label;
            label = Items.Items.NewText(osc.ID, true, 80, TextAnchor.MiddleLeft, true);
            label.transform.SetParent(transform, false);
            label.transform.Rotate(Vector3.forward * -90f);
        }

        void BuildPrivateObject()
        {
            // build priv mem;
            privMem.BuildMem();
            privMem.LinkPrivPub();
            privMem.Explode(false, false, null);

            // build nucleus;
            nucleus.Build();
        }

        public void DestroyObject()
        {
            if (pubMem.built)
                pubMem.Dstroy();
        }

        void DestroyPrivateObject()
        {
            if (nucleus.built)
                nucleus.Dstroy();
            if (privMem.built)
                privMem.Dstroy();
        }

        // ACTION Functions;
        public void Explode(bool passExp, Animation anim)
        {
            // Explode - all functions/vars are visible and full size / Collapse - Public Functions are miniture and visible - set from based on current position;
            exp = passExp;

            // Declare mode for mem reference (directed/fan) / Show hide privem;
            if (exp)
            {
                mode = 1;
                BuildPrivateObject();
                privMem.gameObject.SetActive(true);
            }
            else
            {
                mode = 0;

                // ensure that functions are collapsed;
                foreach (FunctionDeclGC fC in privMem.fdgcList)
                    if (fC.exp)
                        fC.Explode(false, false, false, null);

                foreach (FunctionDeclGC fC in pubMem.fdgcList)
                    if (fC.exp)
                        fC.Explode(false, false, false, null);
            }

            // Animate explode/collapse of membranes/nucleus;
            if (exp || (!exp && !privMem.firstExp))
            {
                privMem.Explode(passExp, false, anim);
                nucleus.Explode(passExp, anim);
            }
            else
                pubMem.Explode(passExp, false, anim);


            // Grow/shrink object label;
            float sclr = 1f * Settings.globalScale;
            if (label.text.fontSize > 400)
                sclr = (label.text.fontSize / 400f) * Settings.globalScale;
            label.transform.localScale =
                exp
                    ? new Vector3(.01f * sclr, .01f * sclr, .01f * sclr)
                    : new Vector3(.005f * sclr, .005f * sclr, .005f * sclr);
        }

        public void Retract(Animation passAnim)
        {
            EnableColliders(false);
            fromPosition = transform.localPosition;

            // retract parent OBJ;     
            if (exp)
            {
                if (pubMem.AllCollapsed() && privMem.AllCollapsed())
                {
                    // Parent OBJ is fully collapsed and can be set to min radius relative to main;
                    if (exp && pubMem.AllCollapsed() && privMem.AllCollapsed())
                        minObjR = pubMem.toMemR + objRPad;
                    toPosition = new Vector3(-minObjR * Mathf.Sin(transform.localEulerAngles.y * Mathf.PI / 180f),
                        transform.localPosition.y, -minObjR * Mathf.Cos(transform.localEulerAngles.y * Mathf.PI / 180f));
                }
                else
                {
                    // retract parent OBJ to distance of tallest functionC;
                    toPosition = new Vector3(
                        -(pubMem.toMemR + defaultMinObjR) * Mathf.Sin(transform.localEulerAngles.y * Mathf.PI / 180f),
                        transform.localPosition.y,
                        -(pubMem.toMemR + defaultMinObjR) * Mathf.Cos(transform.localEulerAngles.y * Mathf.PI / 180f));
                    // SetLargestObjR();
                }
            }
            else
                toPosition = new Vector3(
                    -(exp ? 0f : 1f) * minCollapsedObjR * Mathf.Sin(transform.localEulerAngles.y * Mathf.PI / 180f),
                    transform.localPosition.y,
                    -(exp ? 0f : 1f) * minCollapsedObjR * Mathf.Cos(transform.localEulerAngles.y * Mathf.PI / 180f));

            if (passAnim != null)
            {
                passAnim.lerperList.Add(Retractor);
                passAnim.onCompleteList.Add(RetractComplete);
            }
            else
            {
                Retractor(1f);
                RetractComplete();
            }
        }

        public void Retractor(float lerp)
        {
            transform.localPosition = Vector3.Lerp(fromPosition, toPosition, lerp);
            Vector3 invTr = transform.InverseTransformPoint(osc.psc.transform.position);
            anchorWP.transform.localPosition = new Vector3(invTr.x, 0f, invTr.z);
            pubMem.UpdateConduitWPs();
        }

        public void RetractComplete()
        {
            EnableColliders(true);
            if (!exp)
                DestroyPrivateObject();
        }

        public void SetState(int passState, int passCD)
        {
            nucleus.StartCoroutine(nucleus.SetState(passState, passCD));
        }

        public void EnableColliders(bool passEnable)
        {
            collidersOn = passEnable;
            foreach (FunctionDeclGC fC in pubMem.fdgcList)
                fC.ShowAllBounds(passEnable);

            if (exp)
                foreach (FunctionDeclGC fC in privMem.fdgcList)
                    fC.ShowAllBounds(passEnable);
        }

        public void UpdateAllExtLinkGs()
        {
            foreach (LinkGroup linkG in extLinkGs)
                if (linkG.gameObject.activeInHierarchy)
                    linkG.StartCoroutine(linkG.UpdateLinks());
        }

        // Unused Overrides;
        public override IEnumerator GraphicalError()
        {
            yield return null;
        }

        public override IEnumerator GraphicalSolve(params int[] values)
        {
            yield return null;
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            yield return null;
        }
    }
}