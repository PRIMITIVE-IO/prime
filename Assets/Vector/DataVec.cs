using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public struct FloatPt {
    // floating point representation;
    public string values;
    public int pointPosition;
    public FloatPt(string passValues, int passPointPos) {
        values = passValues;
        pointPosition = passPointPos;
    }
}

/* DATA is a vector of Trits that sum to a value;
*/

public class DataVec : Vector {
    // Persistent Objects;
    public List<int> dataArr = new List<int>(); // [1,0,-1...];
    public List<Trit> tritArr = new List<Trit>(); // [trit,trit,trit...];        

    public string labelText = "";

    // State Vars;
    public int pointPos = 0; // intiger position of point position in data array;
    public bool pos = true; // data is positive or negative;
    public string type;

    // INIT Functions;
    void Awake() {
        // create label;
        //  labelText = Items.NewText("", false, 20, TextAnchor.MiddleCenter, true);
        //  labelText.transform.SetParent(transform);
        exp = false;
        //  labelText.gameObject.SetActive(false);
    }

    // ACTION Functions;
    public void SetDec(int passNum) {
        // Set value of Data with a decimal int;
        pos = true;
        if (passNum < 0)
            pos = false;

        if (exp)
            Set(DecimalToBinary(Mathf.Abs((float)passNum)));
        else {
            // only draw one cylinder;
            //labelText.text = passNum.ToString();
            int val = 0;
            if (passNum > 0)
                val = 1;
            else if (passNum < 0)
                val = -1;
            if (tritArr.Count == 0)
                AddTrit(val);
            StartCoroutine(Collapse(0));
        }

    }

    public void Set(FloatPt flPt) {
        // Set value of Data with a string of 1010...;
        pointPos = flPt.pointPosition;

        // make current tritArr and dataArr same length as float pt;
        while (flPt.values.Length > dataArr.Count)
            AddTrit(0);

        while (flPt.values.Length < dataArr.Count)
            RemoveTritAt(dataArr.Count - 1);

        string comp = "1";
        // build dataArr from LSB up;
        for (int ii = flPt.values.Length - 1; ii >= 0; ii--) {
            if (flPt.values[ii] == comp[0]) {
                // ON trit;
                if (pos)
                    tritArr[tritArr.Count - 1 - ii].SetState(1, 0);
                else
                    tritArr[tritArr.Count - 1 - ii].SetState(-1, 0);
                dataArr[dataArr.Count - 1 - ii] = 1;
            }
            else {
                // OFF trit;
                tritArr[tritArr.Count - 1 - ii].SetState(0, 0);
                dataArr[dataArr.Count - 1 - ii] = 0;
            }
        }
        UpdateLabel();
    }

    public void AddTrit(int val) {
        // add Trit of val -1 , 0 , or 1;
        dataArr.Add(val);
        Trit addTrit = NewTrit();
        addTrit.parent = this;
        addTrit.transform.parent = transform;
        addTrit.transform.localEulerAngles = Vector3.zero;

        if (tritArr.Count > 0 && exp) {
            // put new trit at top of stack;
            addTrit.transform.position = tritArr[tritArr.Count - 1].transform.position + new Vector3(0f, exD, 0f);
            addTrit.transform.localScale = new Vector3(bigR, bigR / 12f, bigR);
        }
        else {
            // collapse trits;
            addTrit.transform.localPosition = Vector3.zero;
            foreach (Trit tr in tritArr)
                tr.gameObject.SetActive(false);
        }
        tritArr.Add(addTrit);

        if (exp) {
            // put label at top of stack;
            //labelText.transform.localPosition = tritArr[tritArr.Count - 1].transform.localPosition;
            // labelText.transform.Translate(Vector3.back * exD);
        }

        // set trit val;
        addTrit.SetState(val, 0);
    }

    public void RemoveTritAt(int ind) {
        Trit rem = tritArr[ind];
        rem.StopAllCoroutines();
        Destroy(rem.gameObject);
        rem.parent = null;
        dataArr.RemoveAt(ind);
        tritArr.RemoveAt(ind);
    }

    Trit NewTrit() {
        GameObject tritGO;
        if (type == "INT")
            tritGO = Instantiate(Shapes.cylinder.gameObject);
        else if (type == "CHAR")
            tritGO = Instantiate(Shapes.tri.gameObject);
        else if (type == "FLOAT")
            tritGO = Instantiate(Shapes.hex.gameObject);
        else
            tritGO = new GameObject();
        tritGO.SetActive(true);
        tritGO.transform.localScale = new Vector3(smallR, smallR * .3f, smallR);
        Polygon tritPoly = tritGO.GetComponent<Polygon>();

        Trit newTrit = tritPoly.gameObject.AddComponent<Trit>();
        newTrit.type = type;

        tritPoly.rend.material = Settings.mainMat;
        //newTrit.rend.material.SetFloat("_Outline", .02f);
        newTrit.tag = "TRIT";
        newTrit.name = tritPoly.gameObject.tag;
        return newTrit;
    }

    public void UpdateLabel() {
        labelText = BinaryToDecimal(GetBinVal()).ToString();
        //  name = "DATA:" + labelText.text.ToString();
    }

    public override void Show(bool passShow) {
        base.Show(passShow);
        if (exp)
            foreach (Trit trit in tritArr)
                trit.Show(passShow);
        else
            tritArr[tritArr.Count - 1].Show(passShow);
        //labelText.gameObject.SetActive(passShow);
    }

    public override void AutoDestroy() {
        tritArr.Clear();
        dataArr.Clear();
        //  Destroy(labelText.gameObject);
        // labelText = null;
        Destroy(gameObject);
    }

    public override Vector Clone() {
        return (Vector)Items.NewData(new GameObject(), System.Convert.ToInt32(labelText));
    }

    protected override IEnumerator Expand(int passCD) {
        foreach (Trit trit in tritArr)
            trit.gameObject.SetActive(true); // all trits active on start;
                                             //  labelText.gameObject.SetActive(true);

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Expander(1f / ii);
            //yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        Expander(1f);

    }

    // ANIMATION Functions;
    void Expander(float lerp) {
        // stack and enlarge each trit;
        int count = 0;
        foreach (Trit trit2 in tritArr) {
            trit2.transform.localPosition = Vector3.Lerp(trit2.transform.localPosition, new Vector3(0f, (count - pointPos) * exD, 0f), lerp);
            trit2.transform.localScale = Vector3.Lerp(trit2.transform.localScale, new Vector3(bigR, bigR / 12f, bigR), lerp);
            count++;
        }

        // position label at top of stack;
        // labelText.transform.localPosition = tritArr[tritArr.Count - 1].transform.localPosition;
        // labelText.transform.Translate(Vector3.back * exD);
        //    labelText.transform.Translate(Vector3.up * labelText.Height * .5f);
    }

    public override void Exploder(float lerp) {
    }

    protected override IEnumerator Collapse(int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Collapser(1f / ii);
            // yield return new WaitForFixedUpdate();
            yield return null;
        }
        Collapser(1f);

        // on complete: switch off all bits except MSB;
        for (int jj = 0; jj < tritArr.Count - 1; jj++)
            tritArr[jj].gameObject.SetActive(false);

        // switch off label;
        // labelText.gameObject.SetActive(false);

    }

    void Collapser(float lerp) {
        foreach (Trit trit in tritArr) {
            trit.transform.localPosition = Vector3.Lerp(trit.transform.localPosition, Vector3.zero, lerp);
            trit.transform.localScale = Vector3.Lerp(trit.transform.localScale, new Vector3(smallR, smallR * .3f, smallR), lerp);
        }
        //  labelText.transform.localPosition = tritArr[tritArr.Count - 1].transform.localPosition;
        // labelText.transform.Translate(Vector3.back * .5f * Settings.globalScale);
        //   labelText.transform.Translate(Vector3.up * labelText.Height * .5f);
    }

    // REFERENCE Functions;
    public FloatPt GetBinVal() {
        string retString = "";
        for (int ii = dataArr.Count - 1; ii >= 0; ii--)
            retString += dataArr[ii].ToString();
        if (retString.Equals(""))
            retString = "0";
        return new FloatPt(retString, pointPos);
    }

    float BinaryToDecimal(FloatPt flPt) {
        int ii = 0;
        int num = 0;
        float n = float.Parse(flPt.values);
        while (n > 0) {
            num += (int)(Mathf.Pow(2f, ii) * (n * 0.1f - Mathf.Floor(n * 0.1f)) * 10f);
            n = Mathf.Floor(n * 0.1f);
            ii++;
        }
        return num;
    }

    string MonadDecimalToBinary(float n) {
        // fix zero;
        string bin = "";
        if (n >= 1f)
            return bin + MonadDecimalToBinary(Mathf.Floor(n * 0.5f)) + (n % 2f).ToString();

        return bin;
    }

    FloatPt DecimalToBinary(float n) {
        if (n == 0)
            return new FloatPt("0", 0);

        return new FloatPt(MonadDecimalToBinary(n), 0);
    }

}
