using System;
using System.Collections;
using Items;
using Links;
using Parser.Expr;
using UnityEngine;

namespace Function
{
    public class CallGC : ExprListGC
    {
        // Persistent Objects;
        // External;
        public IOGC receiverIO; // IO;   
        // public Text label;

        // Waypoints;
        //public Waypoint escapeWP; // WP at edge of Public membrane;
        public Waypoint intObWP; // WP between this ObjectGC and other ObjectGC at Pub mem radius;

        // Links;
        public StraightLink escLink1;
        public StraightLink escLink2;
        public LinkGroup myEscLG;

        // Internal
        Polygon spinner;
        float spinRot;
        float spacing = 5f * Settings.globalScale;

        public bool right = true;

        // calibration vars;
        float varD1 = Settings.varD1 * 2f / 3f;

        public CallGC()
        {
            backType = 4;
        }

        // INIT Functions;
        public override void Build()
        {
            built = true;

            InitContGOs();
            BuildWPsAndLinks();

            returnWP.Build();
            returnWP.homePos = new Vector3(0f, wayH, 0f);
            returnWP.transform.localPosition = returnWP.homePos;
            BuildInpWPs();

            StraightLink sL = Items.Items.NewStraightLink(routingWPs[0], returnWP, wpsAndLinksGO.transform);
            internalLinks.Add(sL);

            DrawBase();
            DrawMachinery();
            StartCoroutine(SetState(1, 0));
        }

        public void BuildExternal()
        {
            // add mid routing wp - 0;
            Waypoint midWP = Items.Items.NewWaypoint(false, "RO", false);
            midWP.transform.SetParent(transform, false);
            midWP.transform.localPosition = new Vector3(0f, wayH, -varD1 * .5f);
            midWP.transform.Rotate(Vector3.up, 90f);
            routingWPs.Add(midWP);
            midWP.homePos = midWP.transform.localPosition;

            // add side routing wp - 1;
            Waypoint sideWP = Items.Items.NewWaypoint(false, "RO", false);
            sideWP.transform.SetParent(transform, false);
            sideWP.transform.localPosition = new Vector3(varD1, wayH, -varD1 * .5f);
            sideWP.transform.Rotate(Vector3.up, 90f);
            routingWPs.Add(sideWP);
            sideWP.homePos = midWP.transform.localPosition;

            escLink1 = Items.Items.NewStraightLink(midWP, sideWP,
                GetComponent<ExprListSC>().ParentFunction.fdgc.urWPCont.transform);
            escLink2 = Items.Items.NewStraightLink(sideWP, midWP,
                GetComponent<ExprListSC>().ParentFunction.fdgc.urWPCont
                    .transform); // second link that is temporarily linked back to [0];
            escLink1.detached = true;
            escLink2.detached = true;

            midWP.myEscLink = escLink1;
            sideWP.myEscLink = escLink2;
            sideWP.selfInd = 0;
        }

        public void DestroyExternal()
        {
            escLink1.AutoDestroy();
            escLink2.AutoDestroy();
            escLink1 = null;
            escLink2 = null;

            Destroy(routingWPs[0].gameObject);
            Destroy(routingWPs[1].gameObject);
            routingWPs.Clear();
        }

        protected override void BuildWPsAndLinks()
        {
            // do nothing -- see external;
        }

        public override void DrawMachinery()
        {
            // arrow;
            // <;
            spinner = Items.Items.NewPoly(false);

            Vector3[] verts = new Vector3[4];
            verts[0] = new Vector3(0f, 0f, .3f * varD1 * .5f);
            verts[1] = new Vector3(.3f * varD1 * .7f, 0f, 0f);
            verts[2] = new Vector3(0f, 0f, .3f * -varD1 * .5f);
            verts[3] = new Vector3(.3f * -varD1 * .3f, 0f, 0f);

            int[] ind = new int[6] { 0, 1, 3, 2, 3, 1 };

            spinner.Extrude(verts, ind, .7f * Settings.globalScale, false);
            spinner.transform.SetParent(baseGO.transform, false);
            spinner.transform.localPosition = new Vector3(0f, 0f, -varD1 * .5f);

            machineModels.Add(spinner);

            base.DrawMachinery();
            /*
        label = Items.NewText(name, false, 20, TextAnchor.MiddleLeft, true);
        label.transform.SetParent(transform, false);
        label.gameObject.SetActive(false);
        label.transform.localPosition = new Vector3(varD1 * .5f + .5f * Settings.globalScale, 0f, -varD1 * .5f - 1f * Settings.globalScale);
    */
        }

        // ACTION Functions;
        public override void SmartClone()
        {
            base.SmartClone();
        }

        public override void SmartDestroy()
        {
            base.SmartDestroy();
        }

        public override IEnumerator GraphicalSolve(params int[] values)
        {
            //SmartClone();

            //int count = 0;
            //foreach (Waypoint wp in inputWPs)
            //{
            //    wp.AddName();
            //    if (!wp.passenger && count > 0)
            //    {
            //        wp.ReceiveVec(Items.NewData(47), 0);
            //    }
            //    ++count;
            //}


            StartCoroutine(SetState(2, Settings.realCountDown));

            //foreach (LinkContainer sendL in sendLinks)
            //{
            //    //sendL.SmartClone();
            //    sendL.Show(true);
            //}

            // rotate switch after vars have left;
            StartCoroutine(DelaySwitch(Settings.realCountDown));

            cycler = StartCoroutine(Cycle());

            //CallSC gc = (CallSC)source;
            //List<Vector> smartVarList = new List<Vector>();
            //for (int i = 0; i < gc.Args.Count; ++i)
            //{
            //    smartVarList.Add(Items.NewData(gc.Args[i]));
            //}

            ////// send all vars to new clone of receiverIO;
            //int count = 0;
            //foreach (LinkContainer sendL in sendLinks)
            //{
            //    smartVarList[count].Toggle(false, Settings.countDown);
            //    if (count == sendLinks.Count - 1)
            //        yield return sendL.StartCoroutine(sendL.SendAB(smartVarList[count], Settings.countDown * Settings.longDMult));
            //    else
            //        sendL.StartCoroutine(sendL.SendAB(smartVarList[count], Settings.countDown * Settings.longDMult));
            //    count++;
            //}

            yield return null;
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            //receiverIO.ioFunct.AutoDestroy();

            //was checking name != sysio
            //if (ioFunct.parentFDGC.parentObj)
            //{
            //    SmartReturn();
            //}

            //StopCoroutine(Cycle());
            yield return null;
        }

        public void Mirror()
        {
            right = false;
            routingWPs[1].transform.localPosition = new Vector3(-varD1, 0f, -varD1 * .5f);
            spinRot = -90f;
            spinner.transform.localRotation = Quaternion.Euler(new Vector3(0f, -180f, 0f));
            //label.alignment = TextAnchor.MiddleRight;
            // label.transform.localPosition = new Vector3(-varD1 * .5f - .5f * Settings.globalScale, 0f, -varD1 * .5f - 1f * Settings.globalScale);
        }

        public override void Select(bool select)
        {
            if (receiverIO)
            {
                if (select)
                {
                    receiverIO.ioFunct.StartCoroutine(receiverIO.ioFunct.SetState(2, Settings.countDown));
                    myEscLG.Establish();
                    myEscLG.StartCoroutine(myEscLG.Blink());
                    //myEscLG.StartCoroutine(myEscLG.SetState(2, Settings.countDown));
                }
                else
                {
                    receiverIO.ioFunct.StartCoroutine(receiverIO.ioFunct.SetState(1, Settings.countDown));
                    myEscLG.Clear();
                    //myEscLG.StartCoroutine(myEscLG.SetState(1, Settings.countDown));
                }
            }

            base.Select(select);
        }

        public override void AutoDestroy()
        {
            throw new NotSupportedException();
            /*
        ioFunct.parentFDGC.parentMem.callFuncts.Remove(this);
        escapeWP.AutoDestroy();
        receiverIO.ioFunct.CallerList.Remove(this);
        base.AutoDestroy();
        */
        }

        public void BuildInpWPs()
        {
            StraightLink sL;
            int count = 0;
            foreach (Waypoint inpWP in inputWPs)
            {
                inpWP.Build();
                inpWP.homePos = new Vector3(spacing * (-(float)inputWPs.Count / 2f + count + .5f), wayH,
                    -varD1 - 2f * Settings.globalScale);
                inpWP.transform.localPosition = inpWP.homePos;

                sL = Items.Items.NewStraightLink(inpWP, routingWPs[0], wpsAndLinksGO.transform);
                internalLinks.Add(sL);

                count++;
            }
        }

        // ANIMATION Functions; 
        public override void Exploder(float lerp)
        {
            // override base so as not to move Routing WPs;
            foreach (Waypoint inpWP in inputWPs) // line or zero for inputs;
                inpWP.MoveTo(Vector3.Lerp(exp ? Vector3.zero : inpWP.homePos, exp ? inpWP.homePos : Vector3.zero, lerp));

            // identify selfIndex to determine spacing from zero;
            float spc = -1f * Settings.globalScale;
            float xV = -1f;
            float zV = 1f;
            float selfInd;
            if (!routingWPs[1].escUp)
            {
                xV = 1f;
                selfInd = routingWPs[1].intInd - 1;
            }
            else
                selfInd = routingWPs[1].extInd;

            // determine positions;
            Vector3 rou0Collapse = new(spc * selfInd * xV, 0f, spc * selfInd * zV);
            Vector3 rou1Collapse = new(10f * Settings.globalScale - spc * selfInd * zV, 0f, spc * selfInd * zV);
            Vector3 tipPos = Vector3.zero;
            if (routingWPs[1].myTip)
                tipPos = new Vector3(transform.InverseTransformPoint(routingWPs[1].myTip.transform.position).x, 0f,
                    -varD1 * .5f);

            // move rou0 to exp or collapse;
            routingWPs[0].MoveTo(Vector3.Lerp(exp ? rou0Collapse : routingWPs[0].homePos,
                exp ? routingWPs[0].homePos : rou0Collapse, lerp));

            if (!routingWPs[1].escUp) // move escWP to exp or collapsed position;
                routingWPs[1].MoveTo(Vector3.Lerp(exp ? rou0Collapse : tipPos, exp ? tipPos : rou0Collapse, lerp));
            else
                routingWPs[1].MoveTo(Vector3.Lerp(exp ? rou1Collapse : tipPos, exp ? tipPos : rou1Collapse, lerp));
        }

        IEnumerator DelaySwitch(int passCD)
        {
            // wait;
            for (int ii = passCD; ii > 1; ii--)
            {
                //  yield return new WaitForFixedUpdate();
                yield return null;
            }

            // on complete;
            StartCoroutine(Switch(Settings.realCountDown));
        }

        IEnumerator Switch(int passCD)
        {
            // animate;
            Quaternion final = Quaternion.Euler(new Vector3(0f, spinRot, 0f));
            for (int ii = passCD; ii > 1; ii--)
            {
                spinner.transform.localRotation =
                    Quaternion.Lerp(spinner.transform.localRotation, final, (float)(passCD - ii) / passCD);
                //  yield return new WaitForFixedUpdate();
                yield return null;
            }

            // on complete;
            spinner.transform.localRotation = final;
        }
    }
}