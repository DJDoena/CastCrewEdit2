using DoenaSoft.DVDProfiler.CastCrewEdit2;
using System;

internal interface ILogger
{
    void LogChange(PersonInfo oldPerson
        , PersonInfo newPerson);

    void LogChange(PersonInfo oldPerson
        , string newLink);

    void LogException(Exception exception, PersonInfo person);
}