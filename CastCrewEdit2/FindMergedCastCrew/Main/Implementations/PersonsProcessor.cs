using DoenaSoft.AbstractionLayer.WebServices;
using DoenaSoft.DVDProfiler.CastCrewEdit2;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DoenaSoft.DVDProfiler.FindMergedCastCrew.Main.Implementations
{
    internal delegate bool TryGetValue(string key, out PersonInfo value);

    internal sealed class PersonsProcessor : IPersonsProcessor
    {
        private const int MaxTasks = 5;

        private readonly IProcessData ProcessData;

        private readonly ILog Log;

        private readonly IWebServices WebServices;

        private readonly CancellationToken CancellationToken;

        private readonly object RemovalLock;

        private readonly object UpdateLock;

        private Dictionary<string, PersonInfo> PersonInfos { get; set; }

        private int Step { get; set; }

        private int ProgressMax { get; set; }

        private HashSet<string> Removals
            => (ProcessData.Removals);

        private Dictionary<string, string> Updates
            => (ProcessData.Updates);

        private HashSet<string> ProcessedPersons
            => (ProcessData.ProcessedPersons);

        public PersonsProcessor(IProcessData processData
            , ILog log
            , IWebServices webServices
            , CancellationToken cancellationToken)
        {
            ProcessData = processData;
            Log = log;
            WebServices = webServices;
            CancellationToken = cancellationToken;

            RemovalLock = new object();
            UpdateLock = new object();
        }

        #region IPersonsProcessor

        public event EventHandler<EventArgs<int>> ProgressMaxChanged;

        public event EventHandler<EventArgs<int>> ProgressValueChanged;

        public PersonInfos Process(PersonInfos persons)
        {
            this.Initialize(persons);

            this.Process();

            this.RemoveOldDuplicates();

            this.UpdateNewLinks();

            var personInfos = this.GetOutput();

            return (personInfos);
        }

        #endregion

        #region Initialization

        private void Initialize(PersonInfos persons)
        {
            this.PersonInfos = this.GetDictionary(persons);

            this.ProgressMax = this.PersonInfos.Count;

            this.FireProgressMaxChanged();

            this.FireProgressValueChanged(0);
        }

        private Dictionary<string, PersonInfo> GetDictionary(PersonInfos list)
        {
            var dict = new Dictionary<string, PersonInfo>(list.PersonInfoList.Length);

            var sorted = new List<PersonInfo>(list.PersonInfoList);

            sorted.Sort((left, right) => right.LastModified.CompareTo(left.LastModified));

            foreach (var pi in sorted)
            {
                dict.Add(pi.PersonLink, pi);
            }

            return (dict);
        }

        private int GetStep()
        {
            var maxSteps = (this.ProgressMax > 10000) ? 1000 : 100;

            var step = 1;

            if (this.ProgressMax > maxSteps)
            {
                step = this.ProgressMax / maxSteps;

                if ((this.ProgressMax % maxSteps) != 0)
                {
                    step++;
                }
            }

            return (step);
        }

        #endregion

        #region Process

        private void Process()
        {
            var personInfos = this.PersonInfos.Values.ToList();

            var progress = 0;

            for (var personIndex = 0; personIndex < personInfos.Count;)
            {
                var previousProgress = progress;

                try
                {
                    progress += this.RunTasks(personInfos, ref personIndex);
                }
                catch (AggregateException aggrEx)
                {
                    var ex = aggrEx.InnerExceptions.First();

                    throw (new Exception(aggrEx.Message, ex));
                }

                for (var i = previousProgress; i < progress; i++)
                {
                    this.FireProgressValueChanged(i);
                }

                if (CancellationToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }

        private int RunTasks(List<PersonInfo> personInfos
            , ref int personIndex)
        {
            var maxCount = personInfos.Count;

            var maxTasks = ((personIndex + MaxTasks - 1) < maxCount) ? MaxTasks : (maxCount - personIndex);

            var tasks = new List<Task>(MaxTasks);

            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, personIndex++)
            {
                this.TryRunTask(personInfos[personIndex], tasks);
            }

            Task.WaitAll(tasks.ToArray());

            return (tasks.Count);
        }

        private void TryRunTask(PersonInfo personInfo
            , List<Task> tasks)
        {
            if (this.ProcessedPersons.Contains(personInfo.PersonLink) == false)
            {
                var task = this.ProcessPerson(personInfo);

                tasks.Add(task);

                this.ProcessedPersons.Add(personInfo.PersonLink);
            }
            else
            {
                this.ProgressMax--;

                this.FireProgressMaxChanged();
            }
        }

        private Task ProcessPerson(PersonInfo person)
            => (Task.Run(() => this.ProcessPersonInTask(person)));

        private void ProcessPersonInTask(PersonInfo person)
        {
            IPersonProcessor processor = new PersonProcessor(this.PersonInfos.TryGetValue, this.AddRemoval, this.AddUpdate, Log, WebServices);

            processor.Process(person);
        }

        #endregion

        private void RemoveOldDuplicates()
        {
            foreach (var key in this.Removals)
            {
                this.PersonInfos.Remove(key);
            }
        }

        private void UpdateNewLinks()
        {
            foreach (var kvp in this.Updates)
            {
                this.TryUpdateNewLink(kvp);
            }
        }

        private void TryUpdateNewLink(KeyValuePair<string, string> update)
        {
            if (this.PersonInfos.TryGetValue(update.Key, out var personInfo))
            {
                this.UpdateNewLink(update, personInfo);
            }
        }

        private void UpdateNewLink(KeyValuePair<string, string> update
            , PersonInfo personInfo)
        {
            this.PersonInfos.Remove(update.Key);

            if (this.PersonInfos.ContainsKey(update.Value) == false) //multiple old entries could map to one new entry
            {
                personInfo.PersonLink = update.Value;

                this.PersonInfos.Add(update.Value, personInfo);
            }
        }

        private PersonInfos GetOutput()
        {
            var personInfos = new PersonInfos();

            var list = this.PersonInfos.Values.ToList();

            list.Sort(PersonInfo.CompareForSorting);

            personInfos.PersonInfoList = list.ToArray();

            return (personInfos);
        }

        private void FireProgressValueChanged(int value)
        {
            if ((value % this.Step) == 0)
            {
                ProgressValueChanged?.Invoke(this, new EventArgs<int>(value));
            }
        }

        private void FireProgressMaxChanged()
        {
            this.Step = this.GetStep();

            ProgressMaxChanged?.Invoke(this, new EventArgs<int>(this.ProgressMax));
        }

        #region Delegates

        private void AddRemoval(string link)
        {
            lock (RemovalLock)
            {
                this.Removals.Add(link);
            }
        }

        private string AddUpdate(string oldLink
            , string newLink)
        {
            lock (UpdateLock)
            {
                var otherOldLink = this.Updates.Where(item => item.Value == newLink).FirstOrDefault().Key;

                if (string.IsNullOrEmpty(otherOldLink))
                {
                    this.Updates.Add(oldLink, newLink);
                }

                return (otherOldLink);
            }
        }

        #endregion
    }
}