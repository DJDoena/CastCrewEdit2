using DoenaSoft.AbstractionLayer.WebServices;
using DoenaSoft.DVDProfiler.CastCrewEdit2;
using System;
using System.Text.RegularExpressions;
using System.Threading;

namespace DoenaSoft.DVDProfiler.FindMergedCastCrew.Main.Implementations
{
    internal sealed class PersonProcessor : IPersonProcessor
    {
        private const string PersonUrl = @"http://www.imdb.com/name/";

        private readonly TryGetValue TryGetValue;

        private readonly Action<string> AddRemoval;

        private readonly Func<string, string, string> AddUpdate;

        private readonly ILogger Logger;

        private readonly IWebServices WebServices;

        private static readonly Regex PersonUrlRegex;

        static PersonProcessor()
        {
            PersonUrlRegex = new Regex(@"http://((akas.)*|(www.)*|(us.)*|(german.)*)imdb.(com|de)/name/(?'NameLink'nm[0-9]+)/.*$", RegexOptions.Compiled);
        }

        public PersonProcessor(TryGetValue tryGetValue
            , Action<string> addRemoval
            , Func<string, string, string> addUpdate
            , ILog log
            , IWebServices webServices)
        {
            TryGetValue = tryGetValue;
            AddRemoval = addRemoval;
            AddUpdate = addUpdate;
            WebServices = webServices;

            Logger = new Logger(log);
        }

        public void Process(PersonInfo pi)
        {
            var counter = 0;

            this.ProcessPerson(pi, counter);
        }

        private void ProcessPerson(PersonInfo person
            , int counter)
        {
            try
            {
                this.TryProcessPerson(person);
            }
            catch (Exception ex)
            {
                this.HandleWebException(ex, person, counter);
            }
        }

        #region HandleWebException

        private void HandleWebException(Exception exception
            , PersonInfo person
            , int counter)
        {
            if (ImdbIsBlocking(exception))
            {
                this.HandleDeniedException(person, counter);
            }
            else
            {
                this.HandleException(exception, person, counter);
            }
        }

        private static bool ImdbIsBlocking(Exception exception)
            => ((IsWebException(exception))
                && ((IsBadGateway(exception)) || ((IsServiceUnavailable(exception)))));

        private static bool IsServiceUnavailable(Exception exception)
            => (exception.Message.Contains("503"));

        private static bool IsBadGateway(Exception exception)
            => (exception.Message.Contains("502"));

        private static bool IsWebException(Exception exception)
            => (exception is System.Net.WebException);

        private void HandleDeniedException(PersonInfo person
            , int counter)
        {
            Thread.Sleep(5000);

            this.ProcessPerson(person, counter);
        }

        private void HandleException(Exception exception
            , PersonInfo person
            , int counter)
        {
            counter++;

            if ((counter >= 5) || (PageNotFound(exception)))
            {
                Logger.LogException(exception, person);
            }
            else
            {
                Thread.Sleep(20000);

                this.ProcessPerson(person, counter);
            }
        }

        private static bool PageNotFound(Exception exception)
            => ((IsWebException(exception)) && (exception.Message.Contains("404") || exception.Message.Contains("308")));

        #endregion

        private void TryProcessPerson(PersonInfo person)
        {
            var request = WebServices.CreateWebRequest(PersonUrl + person.PersonLink);

            using (var response = request.GetResponseAsync().GetAwaiter().GetResult())
            {
                this.ProcessResponse(response, person);
            }
        }

        private void ProcessResponse(IWebResponse response
            , PersonInfo oldPerson)
        {
            var responseUri = response.ResponseUri;

            var match = PersonUrlRegex.Match(responseUri);

            if (match.Success)
            {
                var newLink = match.Groups["NameLink"].Value;

                this.TryProcessLink(oldPerson, newLink);
            }
        }

        private void TryProcessLink(PersonInfo oldPerson
            , string newLink)
        {
            if (this.LinkHasChanged(oldPerson.PersonLink, newLink))
            {
                this.ProcessLink(oldPerson, newLink);
            }
        }

        private void ProcessLink(PersonInfo oldPerson
            , string newLink)
        {
            if (TryGetValue(newLink, out var newPerson))
            {
                this.AddRemovalAndLogChange(oldPerson, newPerson);
            }
            else
            {
                this.TryAddUpdate(oldPerson, newLink);
            }
        }

        private void AddRemovalAndLogChange(PersonInfo oldPerson, PersonInfo newPerson)
        {
            AddRemoval(oldPerson.PersonLink);

            Logger.LogChange(oldPerson, newPerson);
        }

        private void TryAddUpdate(PersonInfo oldPerson
            , string newLink)
        {
            var otherOldLink = AddUpdate(oldPerson.PersonLink, newLink);

            if (string.IsNullOrEmpty(otherOldLink))
            {
                Logger.LogChange(oldPerson, newLink);
            }
            else
            {
                TryGetValue(otherOldLink, out var otherOldPerson);

                var newPerson = new PersonInfo(otherOldPerson);

                newPerson.PersonLink = newLink;

                this.AddRemovalAndLogChange(oldPerson, newPerson);
            }
        }

        private bool LinkHasChanged(string oldLink
            , string newLink)
            => (newLink != oldLink);
    }
}