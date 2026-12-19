namespace FlowBizSpec.Parsing;

/// <summary>Keywords of the language.</summary>
internal enum KeywordEnum
{
    /// <summary><c>FLOW</c></summary>
    Flow,

    /// <summary><c>STARTS WHEN</c></summary>
    StartsWhen,

    /// <summary><c>IF</c></summary>
    If,

    /// <summary><c>ELSE IF</c></summary>
    ElseIf,

    /// <summary><c>ELSE</c></summary>
    Else,

    /// <summary><c>FOR EACH</c></summary>
    ForEach,

    /// <summary><c>WHILE</c></summary>
    While,

    /// <summary><c>REPEAT</c></summary>
    Repeat,

    /// <summary><c>UNTIL</c></summary>
    Until,

    /// <summary><c>IN PARALLEL</c></summary>
    InParallel,

    /// <summary><c>BRANCH</c></summary>
    Branch,

    /// <summary><c>WAIT UNTIL</c></summary>
    WaitUntil,

    /// <summary><c>WAIT</c></summary>
    Wait,

    /// <summary><c>ON TIMEOUT</c></summary>
    OnTimeout,

    /// <summary><c>TRY</c></summary>
    Try,

    /// <summary><c>ON FAILURE</c></summary>
    OnFailure,

    /// <summary><c>RUN FLOW</c></summary>
    RunFlow,

    /// <summary><c>FINISH</c></summary>
    Finish,

    /// <summary><c>FAIL</c></summary>
    Fail,
}
