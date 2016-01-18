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
    public static Dictionary<string, Type> Map =
    new Dictionary<string, Type>
    {
            {"+", typeof(AddSemanticController) },
            {"-", typeof(SubSemanticController) },
            {"*", typeof(MultSemanticController) },
            {"%", typeof(ModSemanticController) },
            {"comp", typeof(CompSemanticController) },
    };
}

public static class PrimeStarVisited {
    public static Dictionary<ParserRuleContext, ProgramSemanticController> Visited = new Dictionary<ParserRuleContext, ProgramSemanticController>();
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

    IParseTree tree;
    CommonTokenStream tokens;

    string parentObj = "";
    SymbolTable st;

    //  Transform parentTransform;
    FunctionDeclSemanticController parentF;

    //  List<ExprVarSemanticController> encountered;
    Stack<ExprLetSemanticController> letParents = new Stack<ExprLetSemanticController>();

    // expressions
    public override SemanticController VisitLetExpr([NotNull] PrimeStarParser.LetExprContext context) {
        GameObject go = new GameObject();
        go.name = "letexpr";

        ExprLetSemanticController lesc = go.AddComponent<ExprLetSemanticController>();

        foreach (var binding in context.bindings().binding())
            lesc.Bindings.Add(binding.ID().GetText(), (ExprSemanticController)Visit(binding.expr()));

        lesc.Expr = (ExprSemanticController)Visit(context.expr());
        lesc.Expr.transform.parent = go.transform;

        lesc.Original = ExtractOriginalText(context);

        return lesc;
    }

    public override SemanticController VisitListExpr([NotNull] PrimeStarParser.ListExprContext context) {
        List<ExprSemanticController> ch = new List<ExprSemanticController>();

        for (int i = 0; i < context.list().expr().Length; ++i) {
            ExprSemanticController sc = (ExprSemanticController)Visit(context.list().expr(i));
            ch.Add(sc);
        }

        GameObject go = new GameObject();
        go.name = "listexpr";

        if (ch.Count > 0) {
            // a call to a function
            try {
                //library function
                var ret = (ExprListSemanticController)go.AddComponent(TypeMap.Map[((ExprVarSemanticController)ch[0]).ID]);
                ret.Children = ch;

                foreach (var c in ch)
                    c.transform.parent = ret.transform;

                ret.Original = ExtractOriginalText(context);
                return ret;
            }
            catch (KeyNotFoundException k) {
                // user-defined function
                var are = go.AddComponent<GenericCallSemanticController>();
                are.Children = ch;

                foreach (var c in ch)
                    c.transform.parent = are.transform;

                are.Original = ExtractOriginalText(context);

                return are;
            }
        }
        else //empty list. 
            {
            var a = go.AddComponent<EmptyList>();
            a.Original = ExtractOriginalText(context);
            return a;
        }

    }

    public override SemanticController VisitLitExpr([NotNull] PrimeStarParser.LitExprContext context) {
        GameObject go = new GameObject();
        go.name = "constexpr";
        var ret = go.AddComponent<ExprLiteralSemanticController>();
        ret.Value = Convert.ToInt32(context.literal().GetText());
        ret.Original = ExtractOriginalText(context);

        return ret;
    }

    public override SemanticController VisitOpExpr([NotNull] PrimeStarParser.OpExprContext context) {
        GameObject go = new GameObject();
        go.name = "opexpr";
        var ret = go.AddComponent<ExprVarSemanticController>();
        ret.ID = context.OP().GetText();
        ret.Scope = "op";
        ret.Original = ExtractOriginalText(context);

        return ret;
    }

    public override SemanticController VisitScopedVarExpr([NotNull] PrimeStarParser.ScopedVarExprContext context) {
        // THIS ONE IS NOT USED;
        GameObject go = new GameObject();
        go.name = "varexpr1";
        var ret = go.AddComponent<ExprVarSemanticController>();
        ret.ID = context.ID(1).GetText();
        ret.Scope = context.ID(0).GetText();
        ret.Original = ExtractOriginalText(context);

        return ret;
    }

    public override SemanticController VisitVarExpr([NotNull] PrimeStarParser.VarExprContext context) {
        GameObject go = new GameObject();
        go.name = "varexpr2";
        var ret = go.AddComponent<ExprVarSemanticController>();
        ret.ID = context.ID().GetText();
        ret.Scope = parentObj;
        ret.Original = ExtractOriginalText(context);

        return ret;
    }

    // non-expressions:
    public override SemanticController VisitFunctionDecl([NotNull] PrimeStarParser.FunctionDeclContext context) {
        GameObject go = new GameObject();
        FunctionDeclSemanticController ret = go.AddComponent<FunctionDeclSemanticController>();

        parentF = ret;

        string name = context.ID().GetText();

        List<string> paras = new List<string>();
        if (context.@params() != null) {
            for (int i = 0; i < context.@params().param().Length; ++i) {
                string p = context.@params().param(i).ID().GetText();

                paras.Add(p);
            }
        }
        ExprSemanticController expression = (ExprSemanticController)Visit(context.expr());

        ret.priv = context.privacyInd().GetText() == "private";
        ret.ID = name;
        ret.Parameters = paras;
        ret.Expr = expression;

        ret.Original = ExtractOriginalText(context);

        ret.Expr.transform.parent = ret.transform;

        st.Put(name, ret, parentObj);

        parentF = null;
        return ret;
    }

    public override SemanticController VisitObject([NotNull] PrimeStarParser.ObjectContext context) {
        List<FunctionDeclSemanticController> funs = new List<FunctionDeclSemanticController>();

        string id = context.ID().GetText();

        parentObj = id;

        for (int i = 0; i < context.functionDecl().Length; ++i)
            funs.Add((FunctionDeclSemanticController)Visit(context.functionDecl(i)));

        GameObject go = new GameObject();
        ObjectSemanticController ret = go.AddComponent<ObjectSemanticController>();

        ret.Functions = funs;
        foreach (var f in ret.Functions)
            f.transform.parent = ret.transform;

        List<ValDeclSemanticController> vdc = new List<ValDeclSemanticController>();
        for (int i = 0; i < context.valDecl().Length; ++i)
            vdc.Add((ValDeclSemanticController)Visit(context.valDecl(i)));

        ret.Vals = vdc;
        foreach (var v in vdc)
            v.transform.parent = ret.transform;

        ret.ID = id;
        ret.Original = ExtractOriginalText(context);

        parentObj = "";
        return ret;
    }

    public override SemanticController VisitProgram([NotNull] PrimeStarParser.ProgramContext context) {
        if (context.functionDecl().Length != 1)
            throw new ParserException("You need to have exactly one main method.");
        else if (context.functionDecl(0).ID().GetText() != "main")
            throw new ParserException("There must be an objectless method named \"main\" (without quotes).");

        FunctionDeclSemanticController mainFunc = (FunctionDeclSemanticController)Visit(context.functionDecl(0));
        List<ObjectSemanticController> objs = new List<ObjectSemanticController>();
        for (int i = 0; i < context.@object().Length; ++i)
            objs.Add((ObjectSemanticController)Visit(context.@object(i)));

        GameObject go = new GameObject();
        go.name = "program";
        ProgramSemanticController psc = go.AddComponent<ProgramSemanticController>();
        psc.Objects = objs;
        foreach (var o in psc.Objects)
            o.transform.parent = psc.transform;

        psc.MainFunction = mainFunc;
        psc.MainFunction.transform.parent = psc.transform;

        return psc;
    }

    public override SemanticController VisitValDecl([NotNull] PrimeStarParser.ValDeclContext context) {
        GameObject go = new GameObject();

        ValDeclSemanticController vdsc = go.AddComponent<ValDeclSemanticController>();
        vdsc.ID = context.ID().GetText();
        vdsc.value = Convert.ToInt32(context.INT().GetText());
        vdsc.Scope = parentObj;

        st.Put(vdsc.ID, vdsc, parentObj);
        vdsc.Original = ExtractOriginalText(context);

        return vdsc;
    }

    Parser() { } // there should be a compiler error if default constructor is called. 

    public Parser(string fileName, bool read) {
        //StreamReader inputStream = new StreamReader(fileName);
        //AntlrInputStream input = new AntlrInputStream(inputStream.ReadToEnd());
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
        if (sc is ProgramSemanticController) {
            var cast = (ProgramSemanticController)sc;
            foreach (var f in cast.Objects)
                UpdateSymbols(f);
            UpdateSymbols(cast.MainFunction);
        }
        else if (sc is ObjectSemanticController) {
            var cast = (ObjectSemanticController)sc;
            foreach (var f in cast.Functions)
                UpdateSymbols(f);
        }
        else if (sc is FunctionDeclSemanticController) {
            var cast = (FunctionDeclSemanticController)sc;
            parentF = cast;
            UpdateSymbols(cast.Expr);
            parentF = null;
        }
        else if (sc is ExprListSemanticController) {
            var cast = (ExprListSemanticController)sc;
            cast.ParentFunction = parentF;
            foreach (var child in cast.Children)
                UpdateSymbols(child);
        }
        else if (sc is ExprLetSemanticController) {
            var cast = (ExprLetSemanticController)sc;
            cast.ParentFunction = parentF;
            letParents.Push(cast);
            foreach (var binding in cast.Bindings)
                UpdateSymbols(binding.Value);

            UpdateSymbols(cast.Expr);
            letParents.Pop();
        }
        else if (sc is ExprVarSemanticController) {
            var cast = sc as ExprVarSemanticController;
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
        if (sc is ProgramSemanticController) {
            var cast = (ProgramSemanticController)sc;
            foreach (var f in cast.Objects)
                LinkRefs(f);
            LinkRefs(cast.MainFunction);
        }
        else if (sc is ObjectSemanticController) {
            var cast = (ObjectSemanticController)sc;
            foreach (var f in cast.Functions)
                LinkRefs(f);
        }
        else if (sc is FunctionDeclSemanticController) {
            var cast = (FunctionDeclSemanticController)sc;
            LinkRefs(cast.Expr);
        }
        else if (sc is ExprListSemanticController) {
            var cast = (ExprListSemanticController)sc;

            if (cast is GenericCallSemanticController) {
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

    public ProgramSemanticController GetProgram(Transform t) {
        st = new SymbolTable();
        //  encountered = new List<ExprVarSemanticController>();
        //  parentTransform = t;

        ProgramSemanticController sc = (ProgramSemanticController)Visit(tree); //add stuff
        UpdateSymbols(sc);

        //CheckSymbols();
        LinkRefs(sc);

        sc.transform.parent = t;
        return sc;
    }

    public T GetGenericSC<T>(T whichType, Transform t) where T : SemanticController {
        st = new SymbolTable();
        // encountered = new List<ExprVarSemanticController>();
        // parentTransform = t;

        SemanticController sc = Visit(tree);
        UpdateSymbols(sc);

        //not linking refs because it will break

        sc.transform.parent = t;
        return (T)sc;
    }

    //reference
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
        if (cmtChannel != null) {
            for (int i = 0; i < cmtChannel.Count; ++i) {
                IToken cmt = cmtChannel[i];
                if (cmt != null) {
                    s += cmt.Text;
                }
            }
        }
        return s;
    }
}

