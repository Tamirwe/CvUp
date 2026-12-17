using AiLibrary.SearchCvs;
using AuthLibrary;
using CandsPositionsLibrary;
using CvFilesLibrary;
using CvUpAPI.Controllers;
using DataModelsLibrary.Models;
using DataModelsLibrary.Queries;
using Moq;
using OpenAiLibrary.SearchCvs;
using SearchQualityConsoleApp;

namespace CvUp.Tests
{
    public class AiSearchTests
    {
        private readonly Mock<ICandsServise> _cands = new();
        private readonly Mock<ICandsListsServise> _lists = new();
        private readonly Mock<ISearchCvsService> _ai = new();
        private List<int>? _idsSentToAi = [-1];

        private CandController Controller(List<int> textResults, List<int> aiResults)
        {
            _lists.Setup(x => x.ComplexSearchCands(It.IsAny<int>(), It.IsAny<SearchTermsModel>()))
                .ReturnsAsync(textResults.Select((id, i) => new SearchEntry { Id = id, Score = 100 - i }).ToList());
            _cands.Setup(x => x.SearchForAiFilter(It.IsAny<searchCandCvModel>()))
                .ReturnsAsync(textResults.Select(id => new SearchEntry { Id = id }).ToList());
            // Like the real query, the list comes back in its own order and not in the order of the ids.
            _lists.Setup(x => x.GetCandsList(It.IsAny<int>(), It.IsAny<List<int>?>()))
                .ReturnsAsync((int _, List<int>? ids) => ids!.Order().Select(id => (CandModel?)new CandModel { candidateId = id }).ToList());
            _ai.Setup(x => x.SearchCvs(It.IsAny<string>(), It.IsAny<List<int>?>(), It.IsAny<int>()))
                .Callback((string _, List<int>? ids, int _) => _idsSentToAi = ids)
                .ReturnsAsync(aiResults.Select((id, i) => new AiCandidateSearchModel { candidateId = id, distance = i * 0.1 }).ToList());

            return new CandController(_cands.Object, _lists.Object, Mock.Of<IPositionsServise>(), Mock.Of<IAuthServise>(),
                Mock.Of<ICvsFilesService>(), _ai.Object, Mock.Of<IMergeDuplicatesCandsService>());
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task SearchForm_ShowsCandidatesInAiOrder(bool isIndexSearch)
        {
            var controller = Controller(textResults: [1, 2, 3], aiResults: [2, 3, 1]);

            var result = await controller.SearchCandsByUiSearchForm(new SearchTermsModel
            {
                MustHave = ["x"], AiSearchPhrase = "phrase", IsAiSearch = true, IsIndexSearch = isIndexSearch
            });

            Assert.Equal([2, 3, 1], result.Select(c => c!.candidateId));
        }

        [Fact]
        public async Task SearchForm_TextSearchFoundNobody_AiDoesNotSearchEveryone()
        {
            var controller = Controller(textResults: [], aiResults: []);

            await controller.SearchCandsByUiSearchForm(new SearchTermsModel { MustHave = ["x"], AiSearchPhrase = "phrase", IsAiSearch = true });

            Assert.NotNull(_idsSentToAi);
            Assert.Empty(_idsSentToAi);
        }

        [Fact]
        public async Task SearchForm_AiOnly_SearchesEveryone()
        {
            var controller = Controller(textResults: [], aiResults: []);

            await controller.SearchCandsByUiSearchForm(new SearchTermsModel { AiSearchPhrase = "phrase", IsAiSearch = true, IsIndexSearch = false });

            Assert.Null(_idsSentToAi);
        }

        [Theory]
        [InlineData("accountant", false)]
        [InlineData(null, true)]
        [InlineData(" , ", true)]
        public async Task AiSearchCands_NoTextResults_SearchesEveryoneOnlyWithoutFilter(string? filter, bool searchesEveryone)
        {
            var controller = Controller(textResults: [], aiResults: []);
            _cands.Setup(x => x.MergeAiResultsWithCandsList(It.IsAny<List<CandModel>>(), It.IsAny<List<AiCandidateSearchModel>>())).Returns([]);

            await controller.AiSearchCands(new searchCandCvModel { value = "phrase", luceneFilter = filter });

            Assert.Equal(searchesEveryone, _idsSentToAi == null);
        }

        [Fact]
        public async Task SearchCvs_EmptyCandidateList_ReturnsNothingWithoutCallingOpenAi()
        {
            var openAi = new Mock<IOpenAiSearchCvsService>(MockBehavior.Strict);
            var queries = new Mock<IAiQueries>(MockBehavior.Strict);

            Assert.Empty(await new SearchCvsService(openAi.Object, queries.Object).SearchCvs("phrase", []));
        }

        [Fact]
        public void AiSearchWeights_AddUpToOne()
        {
            var w = new AiSearchWeights();
            Assert.Equal(1, w.Titles + w.Skills + w.Summary + w.Companies, 6);
        }

        [Fact]
        public void Metrics_FoundInTop_CountsOnlyTheFirstResults() =>
            Assert.Equal(0.5, Metrics.FoundInTop([5, 1, 9, 2], [1, 2], 3));

        [Fact]
        public void Metrics_SeparationByScore_CountsTiesAsHalf()
        {
            Assert.Equal(0.875, Metrics.SeparationByScore([80, 50], [50, 40]));
            Assert.Null(Metrics.SeparationByScore([80], []));
        }

        [Fact]
        public void CvReader_RemovesContactsAndKeepsYears()
        {
            var text = CvReader.RemoveContacts("Dana Levi 054-123-4567 dana@x.com 2015-2018 Developer, +972 54 1234567, 2019 - 2021 ID 012345678", ["Dana", "Levi"]);

            Assert.Equal("[name] [name] [number] [email] 2015-2018 Developer, [number], 2019 - 2021 ID [number]", text);
        }

        [Fact]
        public void Metrics_Separation()
        {
            Assert.Equal(1, Metrics.Separation([1, 2, 8, 9], new HashSet<int> { 1, 2 }));
            Assert.Equal(0, Metrics.Separation([8, 9, 1, 2], new HashSet<int> { 1, 2 }));
            Assert.Equal(0.5, Metrics.Separation([1, 8, 9, 2], new HashSet<int> { 1, 2 }));
            Assert.Null(Metrics.Separation([1, 2], new HashSet<int> { 1, 2 }));
        }
    }
}
