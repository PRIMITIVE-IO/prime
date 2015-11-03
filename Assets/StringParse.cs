using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public static class StringParse {

    public static string FirstLine(string passS) {
        return passS.Substring(0, passS.IndexOf(";"));
    }

    public static string ChopLine(string passS) {
        return passS.Substring(passS.IndexOf(";") + 3); // skip over ; and \r\n;
    }

    public static string TextAfterChar(string passLine, string mark) {
        return passLine.Substring(passLine.IndexOf(mark) + 1, passLine.Length - passLine.IndexOf(mark) - 1);
    }

    public static string TextBeforeChar(string passLine, string mark) {
        return passLine.Substring(0, passLine.IndexOf(mark));
    }

    public static string Block(string passS, string start, string upTo) {
        if (passS.IndexOf(start) < 0) {
            return "";
        }
        return passS.Substring(passS.IndexOf(start), passS.IndexOf(upTo) - passS.IndexOf(start));
    }

    public static string ChopBlock(string passS, string upTo) {
        return passS.Substring(passS.IndexOf(upTo) + upTo.Length, passS.Length - passS.IndexOf(upTo) - upTo.Length);
    }

    public static string GetLine(string passS, string tag) {
        string linePlusRest = passS.Substring(passS.IndexOf(tag), passS.Length - passS.IndexOf(tag));
        return FirstLine(linePlusRest);
    }

    public static List<string> ParseCommaString(string intString) {
        List<string> retInt = new List<string>();
        while (intString.Contains(",")) {
            retInt.Add(TextBeforeChar(intString, ","));
            intString = TextAfterChar(intString, ",");
        }

        return retInt;
    }

    public static string WriteNucString(Nucleus passNuc) {
        string ret = "Nucleus:";
        foreach (HoldFunct hold in passNuc.NucList) {
            ret = ret + hold.inputWPs[0].labelText.Text.ToString() + "," + hold.varList[0].labelText.Text.ToString() + ",";
        }
        ret = ret + ";\r\n";
        return ret;
    }

    public static string[] ParseFunctParam(string functString) {
        string[] retArr = new string[4];
        for (int ii = 0; ii < 3; ii++) {
            retArr[ii] = TextBeforeChar(functString, ",");
            functString = TextAfterChar(functString, ",");
        }

        if (functString.Length > 0) {
            retArr[3] = TextBeforeChar(functString, ",");
        }
        else {
            retArr[3] = "0";
        }

        return retArr;
    }

    public static bool OnlyNumbers(string passString) {
        foreach (char s in passString.ToCharArray()) {
            if (!s.ToString().Equals("-") && !s.ToString().Equals("0") && !s.ToString().Equals("1") && !s.ToString().Equals("2") && !s.ToString().Equals("3") && !s.ToString().Equals("4") && !s.ToString().Equals("5") && !s.ToString().Equals("6") && !s.ToString().Equals("7") && !s.ToString().Equals("8") && !s.ToString().Equals("9")) {
                return false;
            }
        }
        return true;
    }

    public static List<int> StringToInt(List<string> passList) {
        List<int> retList = new List<int>();
        foreach (string s in passList) {
            retList.Add(System.Convert.ToInt32(s));
        }
        return retList;

    }
}
