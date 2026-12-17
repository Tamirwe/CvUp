---
name: search-quality
description: Measure how good the candidate search is, on past positions with known outcomes. Use before and after any change to the AI search, its weights, the embeddings, the CV analysis, the Lucene search or the search terms prompt, and when asked whether the search finds good candidates.
---

# Search quality check

`CvUpSolution/SearchQualityConsoleApp` runs the real searches for past positions on the dev database, and checks how
many of the candidates that the customer interviewed or accepted are in the first 10, 50 and 100 results.

Run from `CvUpSolution/`:

| Task | Command |
|---|---|
| Searches that recruiters ran (`search_terms`), about 20 seconds | `dotnet run --project SearchQualityConsoleApp` |
| 180 positions with AI-written searches, about 1.5 minutes | add `--wide` |
| Save the result as the baseline to compare with | add `--save-baseline` |
| Try other weights: titles, skills, summary, companies | add `--weights 0.7,0.12,0.13,0.05` |
| Read the positions again, after a database import | add `--new-dataset` (uses OpenAI, `--wide` takes longer) |

Exit code 2 means that a search is clearly worse than the baseline.

## Checking a change

1. Before the change: run with `--wide --save-baseline`.
2. Make the change and run with `--wide`.
3. Believe only BETTER or WORSE. "no clear change" means that the difference can be chance. The default set is small
   (26 positions in December 2026), so use it as a quick check and decide by `--wide`.
4. Run `dotnet test CvUp.Tests` too. It checks the order and the filters, which this tool does not.

## Reading the result

- Compare numbers with each other and with `random`. They are low in absolute terms, because a suitable candidate that
  nobody sent to the customer counts as a miss.
- The "coin toss" line shows whether the AI can tell who gets an interview among candidates a recruiter already chose.
- A warning about the text index means that the local index is older than the database. Rebuild it with
  `LuceneConsoleApp` before judging the text search.
- The tool does not search the recruiter notes, because some were written after the interview and reveal the answer.
  The app does search them, so there the text search finds more.
- The tool repeats the limits of `CandController.SearchCandsByUiSearchForm` (300 to the AI, 100 back). Change both together.

The connection is read only and works only on localhost. The saved files are in `searchQuality` under
`APP_LOCAL_ROOT_FOLDER`, outside git, because they come from real positions. Do not print or copy their texts.

## Experiment: a language model reads the CVs

`--read-cvs MODEL` prints how many CVs would be read and the estimated cost, and sends nothing. Adding
`--max-cost DOLLARS` really sends the CVs to OpenAI, without names and contact details. Ask the user first, with the
estimate. Answers are saved, so a second run pays only for new CVs.

Result of December 2026 (`gpt-6-luna`, 26 positions, 2,545 CVs, $1.11): reading did not clearly improve the order of the
first 100 text results. It scored interviewed candidates above the others sent to the customer in 58.8% of the pairs
(range 46% to 72%), so no clear difference from a coin toss.
