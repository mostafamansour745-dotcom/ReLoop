namespace ReLoop.Api.Data;

public enum ProblemStatus
{
    NotReviewed = 0,
    CouldntSolve = 1,
    SolvedWithHelp = 2,
    SolvedIndependently = 3
}

public enum ReviewResult
{
    CouldntSolve = 1,
    SolvedWithHelp = 2,
    SolvedIndependently = 3
}
