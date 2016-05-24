using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using System.Text;
using UnityEngine;

using System.IO;
using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using PrimeStar;
using Antlr4.Runtime.Misc;

public static class TypeMap {
    // Dictionaries to link string with corresponding script;
    public static Dictionary<string, Type> Map =
    new Dictionary<string, Type>
    {
            {"+", typeof(AddSC) },
            {"-", typeof(SubSC) },
            {"*", typeof(MultSC) },
            {"%", typeof(ModSC) },
            {"comp", typeof(CompSC) },
    };

    public static Dictionary<string, Type> Map2 =
    new Dictionary<string, Type>
    {
            {"+", typeof(AddGC) },
            {"-", typeof(SubGC) },
            {"*", typeof(MultGC) },
            {"%", typeof(ModGC) },
            {"comp", typeof(CompGC) },
    };

}

public static class PrimeStarVisited {
    public static Dictionary<ParserRuleContext, ProgramSC> Visited = new Dictionary<ParserRuleContext, ProgramSC>();
}

public class Highlighter : PrimeStarBaseListener {
    //  private CommonTokenStream tokens;
    //  private TokenStreamRewriter rewriter;

    public Highlighter(CommonTokenStream _tokens) {
        //  tokens = _tokens;
        //   rewriter = new TokenStreamRewriter(tokens);
    }
}

public class Parser : PrimeStarBaseVisitor<SemanticController> {

    //private TokenStreamRewriter rewriter;

    // parse tree values;
    IParseTree tree;
    CommonTokenStream tokens;
    string programName;

    // temp values for assignment between visits;
    ProgramSC psc;
    LinkController LC;
    ObjectSC parentOSC;
    string parentObj = "";
    FunctionDeclSC parentF;
    SymbolTable st;

    //  List<ExprVarSC> encountered;
    Stack<ExprLetSC> letParents = new Stack<ExprLetSC>();

    // expressions:
    public override SemanticController VisitLetExpr([NotNull] PrimeStarParser.LetExprContext context) {
        GameObject go = new GameObject();
        go.name = "letexpr";

        ExprLetSC lesc = go.AddComponent<ExprLetSC>();

        foreach (var binding in context.bindings().binding())
            lesc.Bindings.Add(binding.ID().GetText(), (ExprSC)Visit(binding.expr()));

        lesc.Expr = (ExprSC)Visit(context.expr());
        lesc.Expr.transform.SetParent(go.transform, false);

        lesc.Original = ExtractOriginalText(context);

        return lesc;
    }

    public override SemanticController VisitListExpr([NotNull] PrimeStarParser.ListExprContext context) {
        // create expression;

        // recursive traversal of all children of expression / add all to list;
        List<ExprSC> ch = new List<ExprSC>();
        for (int i = 0; i < context.list().expr().Length; ++i) {
            ExprSC sc = (ExprSC)Visit(context.list().expr(i));
            ch.Add(sc);
        }

        // create container for expression / if it has children -> convert to typed expression;
        GameObject listExprGO = new GameObject();
        if (ch.Count > 0) {
            try {
                //library expression (+,-,*,%,comp) -> set up Semantic and Graphic Controller;
                ExprListSC exprListSC = (ExprListSC)listExprGO.AddComponent(TypeMap.Map[((ExprVarSC)ch[0]).ID]);
                ExprListGC exprListGC = (ExprListGC)exprListSC.gameObject.AddComponent(TypeMap.Map2[((ExprVarSC)ch[0]).ID]);
                SetUpExprSCGC(exprListSC, exprListGC, ch, context);
                listExprGO.name = ch[0].GetComponent<ExprVarSC>().ID;

                return exprListSC;
            }
            catch (KeyNotFoundException k) {
                // user-defined expression (Call) -> set up Call Semantic and Graphic Controller;
                CallSC genCallSC = listExprGO.AddComponent<CallSC>();
                CallGC genCallGC = listExprGO.AddComponent<CallGC>();
                SetUpExprSCGC(genCallSC, genCallGC, ch, context);
                listExprGO.name = genCallSC.scope + "." + genCallSC.symb;
                parentF.fdgc.callList.Add(genCallGC);

                return genCallSC;
            }
        }
        else {
            //empty list. 
            EmptyList emptyList = listExprGO.AddComponent<EmptyList>();
            emptyList.Original = ExtractOriginalText(context);
            emptyList.name = "EmptyList";
            AttachWP(listExprGO, false);

            return emptyList;
        }

    }

    public override SemanticController VisitLitExpr([NotNull] PrimeStarParser.LitExprContext context) {
        GameObject litExprGO = new GameObject();

        ExprLiteralSC litExprSC = litExprGO.AddComponent<ExprLiteralSC>();
        litExprSC.Value = Convert.ToInt32(context.literal().GetText());
        litExprSC.Original = ExtractOriginalText(context);
        litExprGO.name = litExprSC.Value.ToString();

        Items.NewData(litExprGO, litExprSC.Value);
        AttachWP(litExprGO, false);

        return litExprSC;
    }

    public override SemanticController VisitOpExpr([NotNull] PrimeStarParser.OpExprContext context) {
        GameObject opExprGO = new GameObject();
        ExprVarSC exprVarSC = opExprGO.AddComponent<ExprVarSC>();
        exprVarSC.ID = context.OP().GetText();
        opExprGO.name = exprVarSC.ID;
        exprVarSC.Scope = "op";
        exprVarSC.Original = ExtractOriginalText(context);

        AttachWP(opExprGO, false);

        return exprVarSC;
    }

    public override SemanticController VisitScopedVarExpr([NotNull] PrimeStarParser.ScopedVarExprContext context) {
        // Scoped Call;
        GameObject scopedVarExprGO = new GameObject();

        ExprVarSC exprVarSC = scopedVarExprGO.AddComponent<ExprVarSC>();
        exprVarSC.scoped = true;
        exprVarSC.ID = context.ID(1).GetText();
        exprVarSC.Scope = context.ID(0).GetText();
        exprVarSC.Original = ExtractOriginalText(context);
        scopedVarExprGO.name = exprVarSC.ID;

        AttachWP(scopedVarExprGO, true);

        // check zeroArg to not display;
        if (exprVarSC.Source)
            if (exprVarSC.Source.GetComponent<FunctionDeclSC>().Parameters.Count == 0)
                exprVarSC.zeroArg = true;

        return exprVarSC;
    }

    public override SemanticController VisitVarExpr([NotNull] PrimeStarParser.VarExprContext context) {
        // Local Call;
        GameObject varExprGO = new GameObject();

        ExprVarSC exprVarSC = varExprGO.AddComponent<ExprVarSC>();
        exprVarSC.ID = context.ID().GetText();
        exprVarSC.Scope = parentObj;
        exprVarSC.Original = ExtractOriginalText(context);
        varExprGO.name = exprVarSC.ID;

        AttachWP(varExprGO, true);


        return exprVarSC;
    }

    // containers:
    public override SemanticController VisitProgram([NotNull] PrimeStarParser.ProgramContext context) {
        // create program container;
        GameObject progGO = Items.NewProg();
        progGO.name = programName;

        // assign references for tree traversal;
        psc = progGO.GetComponent<ProgramSC>();
        LC = progGO.GetComponent<LinkController>();

        // Check for main function;
        if (context.functionDecl().Length != 1)
            throw new ParserException("You need to have exactly one main method.");
        else if (context.functionDecl(0).ID().GetText() != "main")
            throw new ParserException("There must be an objectless method named \"main\" (without quotes).");

        // Begin tree traversal and generate main and objects;
        FunctionDeclSC mainFunc = (FunctionDeclSC)Visit(context.functionDecl(0));
        List<ObjectSC> objs = new List<ObjectSC>();
        ObjectSC osc;
        for (int i = 0; i < context.@object().Length; ++i) {
            osc = (ObjectSC)Visit(context.@object(i));
            objs.Add(osc);
            osc.transform.SetParent(progGO.transform, false);
        }

        // Program assignments;
        psc.Objects = objs;
        psc.MainFunction = mainFunc;
        psc.MainFunction.transform.SetParent(psc.transform, false);
        st.Put("", psc, "");

        LC = null;
        return psc;
    }

    public override SemanticController VisitObject([NotNull] PrimeStarParser.ObjectContext context) {
        // Initialize Object Parameters;
        List<FunctionDeclSC> funs = new List<FunctionDeclSC>();
        string id = context.ID().GetText();
        parentObj = id;

        // Create Object container;
        GameObject newObjGO = Items.NewObj();
        ObjectSC objSC = newObjGO.GetComponent<ObjectSC>();
        parentOSC = objSC;
        objSC.psc = psc;
        newObjGO.name = id;

        // Traverse tree and generate function declarations;
        for (int i = 0; i < context.functionDecl().Length; ++i)
            funs.Add((FunctionDeclSC)Visit(context.functionDecl(i)));

        // Set and attach functions to objSC and public or private membrane;
        objSC.Functions = funs;
        foreach (FunctionDeclSC f in objSC.Functions) {
            if (f.priv) {
                f.transform.SetParent(objSC.ogc.privMem.transform, false);
                objSC.ogc.privMem.functCList.Add(f.fdgc);
                f.fdgc.parentMem = objSC.ogc.privMem;
            }
            else {
                f.transform.SetParent(objSC.ogc.pubMem.transform, false);
                objSC.ogc.pubMem.functCList.Add(f.fdgc);
                f.fdgc.parentMem = objSC.ogc.pubMem;
            }
            f.fdgc.parentObj = objSC.ogc;
            f.Scope = parentObj;
        }

        // Traverse tree and generate values;
        List<ValDeclSC> vdc = new List<ValDeclSC>();
        for (int i = 0; i < context.valDecl().Length; ++i)
            vdc.Add((ValDeclSC)Visit(context.valDecl(i)));

        // Set and attach values to objSC;
        objSC.Vals = vdc;
        foreach (var v in vdc)
            v.transform.SetParent(objSC.ogc.nucleus.transform, false);

        // Set ID;
        objSC.ID = id;
        objSC.Original = ExtractOriginalText(context);
        parentObj = "";
        parentOSC = null;
        st.Put("", objSC, objSC.ID);

        return objSC;
    }

    public override SemanticController VisitFunctionDecl([NotNull] PrimeStarParser.FunctionDeclContext context) {
        // Create FD object and add SC and GC scripts;
        GameObject fdGO = Items.NewFunctionDecl();
        FunctionDeclSC fdsc = fdGO.GetComponent<FunctionDeclSC>();
        fdsc.LC = LC;
        fdGO.name = context.ID().GetText();

        FunctionDeclGC fdgc = fdGO.GetComponent<FunctionDeclGC>();

        // external references;
        parentF = fdsc;
        if (parentOSC)
            fdgc.parentObj = parentOSC.ogc;
        string name = context.ID().GetText();

        // Initialize ExprListGC Parameters;
        List<string> paras = new List<string>();
        if (context.@params() != null)
            for (int i = 0; i < context.@params().param().Length; ++i) {
                string p = context.@params().param(i).ID().GetText();
                paras.Add(p);
            }

        // Traverse tree and generate expressions;
        ExprSC expression = (ExprSC)Visit(context.expr());

        // Assign FD values;
        fdsc.priv = context.privacyInd().GetText() == "private";
        fdsc.ID = name;
        fdsc.Parameters = paras;
        fdsc.Expr = expression;
        fdsc.Original = ExtractOriginalText(context);
        fdsc.Expr.transform.SetParent(fdsc.transform, false);

        // assign address for SC reference;
        st.Put(name, fdsc, parentObj);

        fdsc.fdgc.monadList.Reverse();

        parentF = null;
        return fdsc;
    }

    public override SemanticController VisitValDecl([NotNull] PrimeStarParser.ValDeclContext context) {
        GameObject go = new GameObject();
        go.name = context.ID().GetText();

        ValDeclSC vdsc = go.AddComponent<ValDeclSC>();
        vdsc.ID = context.ID().GetText();
        vdsc.value = Convert.ToInt32(context.INT().GetText());
        vdsc.Scope = parentObj;

        ValDeclGC holdGC = go.AddComponent<ValDeclGC>();
        holdGC.pub = false;

        Items.NewData(holdGC.gameObject, vdsc.value);

        st.Put(vdsc.ID, vdsc, parentObj);
        vdsc.Original = ExtractOriginalText(context);

        return vdsc;
    }

    Parser() { } // there should be a compiler error if default constructor is called. 

    public Parser(string fileName, bool read) {
        //StreamReader inputStream = new StreamReader(fileName);
        //AntlrInputStream input = new AntlrInputStream(inputStream.ReadToEnd());
        programName = fileName;
        string file;
        if (read) {
            var or = File.OpenText(fileName);
            file = or.ReadToEnd().ToString();
        }
        else
            file = fileName;
        //string programTemp = @"(obj LOL 
        //                               (def customAdd [a,b] (+ a b) ) 
        //                       )

        //                       (def main (customAdd 1 2))";

        AntlrInputStream input = new AntlrInputStream(file);
        PrimeStarLexer lexer = new PrimeStarLexer(input);
        lexer.RemoveErrorListeners();
        lexer.AddErrorListener(LexerErrorListener.INSTANCE);

        tokens = new CommonTokenStream(lexer);

        //   rewriter = new TokenStreamRewriter(tokens);

        PrimeStarParser parser = new PrimeStarParser(tokens);
        parser.RemoveErrorListeners();
        parser.AddErrorListener(ParserErrorListener.INSTANCE);
        //parser.RemoveErrorListeners();
        //parser.AddErrorListener(DescriptiveErrorListener.INSTANCE);
        tree = parser.program();

    }

    public Parser(string content, int uselessInt) {
        AntlrInputStream input = new AntlrInputStream(content);
        PrimeStarLexer lexer = new PrimeStarLexer(input);
        lexer.RemoveErrorListeners();
        lexer.AddErrorListener(LexerErrorListener.INSTANCE);

        tokens = new CommonTokenStream(lexer);

        // rewriter = new TokenStreamRewriter(tokens);

        PrimeStarParser parser = new PrimeStarParser(tokens);
        parser.RemoveErrorListeners();
        parser.AddErrorListener(ParserErrorListener.INSTANCE);
        //parser.RemoveErrorListeners();
        //parser.AddErrorListener(DescriptiveErrorListener.INSTANCE);
        tree = parser.program();

    }

    void CheckSymbols() {
        //go through the symbol table and double-check that everything's okay.

    }

    void UpdateSymbols(SemanticController sc) {
        // make sure every SC's symbol table is the same.
        sc.ST = st;
        if (sc is ProgramSC) {
            var cast = (ProgramSC)sc;
            foreach (var f in cast.Objects)
                UpdateSymbols(f);
            UpdateSymbols(cast.MainFunction);
        }
        else if (sc is ObjectSC) {
            var cast = (ObjectSC)sc;
            foreach (var f in cast.Functions)
                UpdateSymbols(f);
        }
        else if (sc is FunctionDeclSC) {
            var cast = (FunctionDeclSC)sc;
            parentF = cast;
            UpdateSymbols(cast.Expr);
            parentF = null;
        }
        else if (sc is ExprListSC) {
            var cast = (ExprListSC)sc;
            cast.ParentFunction = parentF;
            foreach (var child in cast.Children)
                UpdateSymbols(child);
        }
        else if (sc is ExprLetSC) {
            var cast = (ExprLetSC)sc;
            cast.ParentFunction = parentF;
            letParents.Push(cast);
            foreach (var binding in cast.Bindings)
                UpdateSymbols(binding.Value);

            UpdateSymbols(cast.Expr);
            letParents.Pop();
        }
        else if (sc is ExprVarSC) {
            var cast = sc as ExprVarSC;
            if (st.IsLocal(cast.ID, cast.Scope)) {
                if (parentF.Parameters.Contains(cast.ID)) {
                    cast.Source = parentF;
                }
                else {
                    bool flag = false;
                    foreach (var let in letParents) {
                        if (let.Bindings.ContainsKey(cast.ID)) {
                            if (flag)
                                throw new ParserException("two declarations of variable " + cast.ID);
                            cast.Source = let.Bindings[cast.ID];
                            flag = true;
                        }
                    }
                    if (!flag)
                        throw new ParserException("variable " + cast.ID + " not found.");
                }
            }
            else if (st.Contains(cast.ID, cast.Scope)) {
                cast.Source = st.GetSC(cast.ID, cast.Scope);
            }
            else if (!st.LibContains(cast.ID)) {
                throw new ParserException("symbol " + ((cast.Scope != "") ? (cast.Scope + ".") : "") + cast.ID + " not found.");
            }

        }
    }

    public void LinkRefs(SemanticController sc) {
        if (sc is ProgramSC) {
            var cast = (ProgramSC)sc;
            foreach (var f in cast.Objects)
                LinkRefs(f);
            LinkRefs(cast.MainFunction);
        }
        else if (sc is ObjectSC) {
            var cast = (ObjectSC)sc;
            foreach (var f in cast.Functions)
                LinkRefs(f);
        }
        else if (sc is FunctionDeclSC) {
            var cast = (FunctionDeclSC)sc;
            LinkRefs(cast.Expr);
        }
        else if (sc is ExprListSC) {
            var cast = (ExprListSC)sc;

            if (cast is CallSC) {
                try {
                    //   var cap = st.GetSC(cast.symb, cast.scope);
                }
                catch (KeyNotFoundException k) {
                    Debug.Log(k);
                    throw new ParserException("Error! Call to undefined function \"" + cast.scope + "." + cast.symb + "\"");
                }
            }

            foreach (var child in cast.Children)
                LinkRefs(child);

        }
    }

    public ProgramSC GetProgram() {
        // init Symbol Table;
        st = new SymbolTable();
        //  encountered = new List<ExprVarSC>();
        //  parentTransform = t;

        // Create Program from tree traversal;
        ProgramSC retpsc = (ProgramSC)Visit(tree);
        psc = null;
        UpdateSymbols(retpsc);

        //CheckSymbols();
        LinkRefs(retpsc);

        return retpsc;
    }

    public T GetGenericSC<T>(T whichType, Transform t) where T : SemanticController {
        st = new SymbolTable();
        // encountered = new List<ExprVarSC>();
        // parentTransform = t;

        SemanticController sc = Visit(tree);
        UpdateSymbols(sc);

        //not linking refs because it will break

        sc.transform.SetParent(t, false);
        return (T)sc;
    }

    // reference
    void RewriteText() {
        //if (cmt.Type == PrimeStarLexer.INT) {
        //    rewriter.InsertBefore(cmt, "<color=000080ff>");
        //    rewriter.InsertAfter(cmt, "</color>");
        //}
    }

    string ExtractOriginalText(Antlr4.Runtime.ParserRuleContext context) {
        string s = "";

        //  IToken semi = context.Start;
        // int ir = semi.TokenIndex;
        var cmtChannel = tokens.GetTokens(context.Start.TokenIndex, context.Stop.TokenIndex);
        if (cmtChannel != null)
            for (int i = 0; i < cmtChannel.Count; ++i) {
                IToken cmt = cmtChannel[i];
                if (cmt != null)
                    s += cmt.Text;

            }

        return s;
    }

    void SetWPsFromExprVars(ExprListGC exprListGC) {
        // set waypoints from exprvars;
        exprListGC.returnWP = exprListGC.SC.GetComponent<ExprListSC>().Children[0].GetComponent<Waypoint>();
        int count = 0;
        foreach (ExprSC c in exprListGC.SC.GetComponent<ExprListSC>().Children) {
            if (count > 0) {
                if (c.GetComponent<Waypoint>())
                    exprListGC.inputWPs.Add(c.GetComponent<Waypoint>());
                else {
                    // child is exprlist -> create routing WP as input;
                    Waypoint newWP = Items.NewWaypoint(false, "O", false);
                    exprListGC.inputWPs.Add(newWP);
                    newWP.transform.SetParent(exprListGC.transform, false);
                }
            }
            count++;
        }
    }

    void SetUpExprSCGC(ExprListSC exprListSC, ExprListGC exprListGC, List<ExprSC> ch, PrimeStarParser.ListExprContext context) {
        // used by VisitListExpr;
        // set up Semantic Controller;
        exprListSC.Children = ch;
        exprListSC.Original = ExtractOriginalText(context);

        foreach (ExprSC c in ch)
            c.transform.SetParent(exprListSC.transform, false);

        // set up Graphic Controller;
        exprListGC.SC = exprListSC;
        exprListSC.GC = exprListGC;
        parentF.fdgc.monadList.Add(exprListGC);
        exprListGC.ioFunct = parentF.fdgc.ioFunct;
        SetWPsFromExprVars(exprListGC);
    }
    
    void AttachWP(GameObject passGO, bool labelShown) {
        Waypoint newWP = passGO.AddComponent<Waypoint>();
        newWP.Show(true, false, labelShown);
    }

}

