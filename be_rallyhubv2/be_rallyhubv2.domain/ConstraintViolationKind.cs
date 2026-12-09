namespace be_rallyhubv2.domain;

public enum ConstraintViolationKind
{
    Other,
    Unique,
    Exclusion,
    Check,
    ForeignKey
}