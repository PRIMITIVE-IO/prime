using System;
using System.Collections;
using System.Collections.Generic;
using Function;
using Items;
using UnityEngine;
using Vector;

/* NUCLEUS: Contains data for Object
 *
 */

namespace Object
{
    public class Nucleus : MonoBehaviour
    {
        // Persistent Objects;
        public List<ValDeclGC> NucList = new(); // list of Holding functions in nucleus;
        public List<Polygon> sectionList = new();
        public List<List<Vector.Vector>> groupList = new();

        GameObject ring;
        public Polygon filler;
        public ObjectGC parentObj;

        // State Vars;
        public int state;
        public bool built;
        public bool exp;
        public float nucR = 3f * Settings.globalScale;
        float ringTh = 1f * Settings.globalScale;
        float fillerAlph;
        float gap = .03f;
        float biAlpha;
        float incAlph;
        float edgePad;

        public Color[] outlineColorList = new Color[5]
            { Settings.noColor, Settings.outOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };

        // INIT Functions;
        public void Build()
        {
            built = true;
            // init ring and filler;
            ring = new GameObject();
            ring.transform.SetParent(transform, false);
            ring.name = "Ring";
            filler = Items.Items.NewPoly(false);
            filler.transform.SetParent(ring.transform, false);
            filler.rend.material.color = Settings.memColor;

            // create new group section (won't always be like this);
            List<Vector.Vector> newList = NewVarGroup();
            groupList.Add(newList);


            // load data;
            foreach (ValDeclSC v in parentObj.osc.Vals)
                BuildData(v);
        }

        public void Dstroy()
        {
            built = false;
            Destroy(ring.gameObject);
            foreach (ValDeclSC v in parentObj.osc.Vals)
            {
                if (v.GetComponent<ValDeclGC>().built)
                {
                    Destroy(v.GetComponent<ValDeclGC>().leg.gameObject);
                    v.GetComponent<ValDeclGC>().leg = null;
                    v.GetComponent<ValDeclGC>().Dstroy();
                }
            }
        }

        // ACTION Functions;
        void BuildData(ValDeclSC data)
        {
            // create hold for data to live in;
            ValDeclGC vdGC = data.GetComponent<ValDeclGC>();
            vdGC.Build();

            vdGC.StartCoroutine(vdGC.SetState(1, 0));

            vdGC.returnWP.SetName(data.ID);
            vdGC.returnWP.Show(true, true);
            AttachHoldNuc(vdGC);
            vdGC.leg = Items.Items.NewPoly(false);
            vdGC.leg.transform.SetParent(vdGC.transform, false);
            vdGC.leg.rend.material.color = Settings.memColor;

            // create dataVec and insert;s
            AttachDataHold(data.GetComponent<DataVec>(), vdGC);
            groupList[0].Add(data.GetComponent<DataVec>());

            // update;
            UpdateR();
        }

        void AttachHoldNuc(ValDeclGC passHold)
        {
            NucList.Add(passHold);
            passHold.transform.SetParent(transform, false);
        }

        void AttachDataHold(DataVec dV, ValDeclGC hF)
        {
            dV.transform.SetParent(hF.returnWP.transform, false);
            hF.inputWPs[0].OrientName(1);
            hF.inputWPs[0].StartCoroutine(hF.inputWPs[0].SetState(1, 0));
        }

        public List<Vector.Vector> NewVarGroup()
        {
            // create wedge that groups vars / also create empty list;
            Polygon newGroup = Items.Items.NewPoly(false);
            newGroup.transform.SetParent(ring.transform, false);
            newGroup.transform.localPosition = Vector3.zero;
            newGroup.rend.material.color = Settings.memColor;
            sectionList.Add(newGroup);
            return new List<Vector.Vector>();
        }

        public void Explode(bool passExp, Animation anim)
        {
            exp = passExp;

            Vector3 currLabPos;
            if (NucList.Count == 0)
            {
                // plain ring;
                filler.DrawRing(nucR + ringTh * .5f, nucR, 1f, 0f);
                currLabPos = parentObj.label.transform.localPosition;
                parentObj.label.transform.localPosition =
                    new Vector3(currLabPos.x, currLabPos.y, -nucR - 4f * Settings.globalScale);
                return;
            }

            filler.gameObject.SetActive(true);
            if (!exp)
            {
                // set collapse to plain ring;
                nucR = 3f * Settings.globalScale;
                fillerAlph = 360f;
            }
            else
            {
                // set explode to ring with R based on num vars;
                UpdateR();
                if (NucList.Count < 8)
                    fillerAlph = (8 - NucList.Count) * 360f / 8f; // has filler less than 8;
                else
                {
                    fillerAlph = 0f;
                    filler.gameObject.SetActive(false);
                }

                // activate vars on exp;
                foreach (ValDeclGC holdF in NucList)
                    holdF.gameObject.SetActive(true);
            }

            // set values;
            biAlpha = (360f - fillerAlph) * .5f;
            incAlph = (360f - fillerAlph) / Math.Max(NucList.Count, 1);
            edgePad = incAlph * .5f - 5f * Settings.globalScale;

            if (anim != null)
            {
                // animate;
                anim.lerperList.Add(Exploder);
                anim.onCompleteList.Add(ExplodeComplete);
            }
            else
            {
                // instant;
                Exploder(1f);
                ExplodeComplete();
            }
        }

        public void Exploder(float lerp)
        {
            // set nuc rotation to face forward;
            transform.localEulerAngles = new Vector3(0f, -biAlpha + edgePad + gap * 360f * .5f, 0f);

            float r;
            if (NucList.Count < 8)
            {
                // Filler "fills in" empty space up to 8 vars;
                r = Mathf.Lerp(3f * Settings.globalScale, nucR, lerp);
                filler.DrawRing(r + ringTh * .5f, r, Mathf.Lerp(0f, fillerAlph / 360f, lerp), 0f);
            }

            // redraw group wedges;
            float prct;
            int count = 0;
            int prevVars = 0;
            int varCount;
            foreach (Polygon sec in sectionList)
            {
                varCount = groupList[count].Count;
                prct = varCount / (float)NucList.Count * (1f - fillerAlph / 360f) - gap;
                r = Mathf.Lerp(exp ? 3f * Settings.globalScale : nucR, exp ? nucR : 3f * Settings.globalScale, lerp);
                sec.DrawRing(r + ringTh, r, Mathf.Lerp(exp ? 0f : prct, exp ? prct : 0f, lerp), 0f);
                sec.transform.localEulerAngles = new Vector3(0f, prevVars * incAlph - edgePad, 0f);
                prevVars += varCount;
                count++;
            }

            filler.transform.localEulerAngles = new Vector3(0f, prevVars * incAlph - edgePad - gap * 360f * .5f, 0f);

            // fan hold functs;
            count = 0;
            foreach (ValDeclGC tempHold in NucList)
            {
                tempHold.transform.localEulerAngles = new Vector3(0f,
                    Mathf.Lerp(exp ? 0f : count * incAlph, exp ? count * incAlph : 0f, lerp), 0f);
                tempHold.transform.localPosition = Vector3.zero;

                // private is at r4 / public is at r7;
                float ext = 4f * Settings.globalScale;
                if (tempHold.pub)
                    ext = 7f * Settings.globalScale;

                tempHold.leg.DrawLine(new Vector3[2] { Vector3.zero, new(0f, 0f, ext) }, .5f * Settings.globalScale, false,
                    2);
                tempHold.leg.transform.localPosition = new Vector3(0f, 0f, nucR);
                tempHold.inputWPs[0].transform.localPosition = new Vector3(0f, 0f, nucR + ext);

                count++;
            }

            Vector3 currLabPos = parentObj.label.transform.localPosition;
            parentObj.label.transform.localPosition = Vector3.Lerp(currLabPos,
                new Vector3(currLabPos.x, currLabPos.y, -nucR - 4f * Settings.globalScale), lerp);
        }

        public void ExplodeComplete()
        {
            foreach (ValDeclGC holdF in NucList)
            {
                if (!exp)
                {
                    holdF.transform.localPosition = new Vector3(0f, 0f, nucR);
                    holdF.returnWP.transform.localPosition = Vector3.zero;
                    holdF.gameObject.SetActive(false);
                }
            }
        }

        // ANIMATION Functions;
        public void UpdateR()
        {
            nucR = (NucList.Count * .5f * Settings.globalScale) / 2f * Mathf.PI + 3f * Settings.globalScale;
        }

        public IEnumerator SetState(int passState, int passCD)
        {
            state = passState;
            filler.rend.material.color = outlineColorList[state];
            foreach (Polygon sec in sectionList)
                sec.rend.material.color = outlineColorList[state];

            yield break;
        }
    }
}