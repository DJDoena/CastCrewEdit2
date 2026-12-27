using DoenaSoft.DVDProfiler.CastCrewEdit2;
using System;

namespace DoenaSoft.DVDProfiler.FindMergedCastCrew.Main
{
    internal interface IPersonsProcessor
    {
        event EventHandler<EventArgs<int>> ProgressMaxChanged;

        event EventHandler<EventArgs<int>> ProgressValueChanged;

        PersonInfos Process(PersonInfos persons);
    }
}