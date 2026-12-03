---
name: rewrite-prose
description: Rewrite a subsystem's or part's comments, its architecture.md, other docs or decision records, out of the hard-to-read prose style that has drifted into this repository, keeping every fact. Use for the rewrite issues that issue 215 lists, or when asked to rewrite prose.
---

# Rewriting prose

Much of this repository's prose, in comments, docs and decision records, is in a style that is hard to read: general-purpose verbs such as "hold", "keep", "take" and "go" in place of precise ones, sentences that start with "What", verbs left implied, pronouns that point forward, and long chains of clauses. Agents imitate the prose they read, so the style spread from session to session. [Decision record 067](../../../docs/decision-records/067-comment-style.md) has the evidence. In short:

- An agent that writes in this repository copies its style, whatever its instructions say.
- An agent that writes from the code alone, without the old prose, writes much more clearly, and a cheap model does it as well as an expensive one.
- Without the old prose, the writer drops facts that the old prose stated, so a reviewer who can see the old prose must check the result.

So a writer works in an isolated workspace, and a reviewer checks its work in the repository. Run each as a subagent, with the model set:

- **Haiku** writes and fixes, both comments and docs.
- **Opus** reviews comments, where the errors are subtle, such as in timing, failure and cancellation.
- **Sonnet** extracts a doc's facts and reviews docs, which is more mechanical.

Decision records use other models: see [their section](#a-decision-record).

## Keeping writers and fixers to files

Writers and fixers on a cheap model have called tools that start or hand off sessions, even when told not to, and one called a tool that ends the turn with a summary. Telling them doesn't stop it reliably, so take the tools away:

- If your harness offers an agent type with only file tools, use it for fixers. They change files that already exist, so reading and editing are enough: name each file in the prompt, since such a type may not be able to search. In Claude Code, `statusline-setup` has only Read and Edit, and has worked well for fixers.
- A writer also searches the code, and a doc's writer creates a file. Use an agent type that can do that without session or turn tools, if there is one.
- Whatever the type, say in the prompt that the subagent must only read and change files and then reply: it must never call a tool that starts, proposes or hands off a session, or one that wraps up a turn. Don't allow such a call if you are asked to.

## Saving tokens

A rewrite of five subsystems used most of a five-hour limit, mostly in the coordinating session and the Opus reviews. So:

- **Coordinate on Sonnet, one issue per fresh session.** The coordinator runs scripts, copies files and passes on reports. Every report and file it reads stays in its context for every later turn.
- **Work on one or two subsystems at a time**, so that few reports arrive at once.
- **Ask every subagent to reply with one line**, such as "Reply with only the number of problems." Its notes are in the files it writes.
- **Check the result by search, not by reading it whole.** The user reviews every line. Search the diff for code changes, for "holds", "takes" and "keeps", and for a citation repeated in one paragraph, and run the doc build. Read only what those turn up.
- **Run a second review only when the first finds many wrong statements**, such as more than 50 problems in a subsystem. Then give the second round's fixes to Opus, still isolated, since those are the points Haiku got wrong.

## Order

- Rewrite a directory's comments before its `architecture.md`, so that the doc's writer can read clean comments.
- Rewrite the docs bottom-up: a directory's `architecture.md` after those of its subdirectories, since it summarizes them.
- Don't commit anything until the user has reviewed all the changes, so that `git diff` shows the whole rewrite. The scripts read the working tree, so a later step sees an earlier one's uncommitted rewrite.
- After the review, make one commit per subsystem or part, its comments and its `architecture.md` together. One PR may cover several.

## Comments

1. Prepare the workspace: `.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -Path <directory> -OutDir <scratch directory>`. It contains the code of Core and the game (C#, shaders and GDScript), with every whole-line comment removed, and an `AGENTS.md` that contains only [the guideline](guideline.md). Lines inside string literals stay, even if they start like comments. Comments at the end of a line of code stay too, and so do `/* */` comments, so check any by hand.
2. **Write.** Give a Haiku subagent the prompt in `prompt.txt`, and tell it the workspace is its project root: it must not read or change anything outside it. Tell it to prefer "receives" to "takes" for arguments, and "contains" to "holds" for containment, as Neil does.
3. Apply the draft: `New-Rewrite.ps1 -OutDir <scratch directory> -Apply`. It warns if anything other than comments changed. Expect warnings: writers change spacing in code, such as `= new()` to `=new()`. For each file it names, compare the workspace's copy with the one in `<scratch directory>\original`, restore the code in the workspace's copy, keeping the new comments, and apply again until there are no warnings. Do this after every apply, since fixers change code too.
4. **Review.** Give an Opus subagent the review prompt below. It writes `review.md` beside the workspace.
5. Read `review.md`, then copy it into the workspace.
6. **Fix.** Tell the Haiku subagent, or a new one, to fix each problem that `review.md` lists, in its own words, changing only comments, and keeping each comment as short as it can be while saying what the reader needs. Where the old comment was `<inheritdoc/>`, tell it to keep exactly that. Reviews tend to miss formulas and derivations that the old comments gave, so search the old comments for them and check that they survive.
7. Apply again, and finish (below).

The review prompt:

> You are reviewing a rewrite of the comments in `<files>` in the repository at `<repository>`. The rewrite is uncommitted, so `git diff` shows it, and `git show HEAD:<path>` shows each file's old comments. Only comments changed. Read anything in the repository you need, but don't change any file except the one you write below.
>
> The old comments are often hard to read, so they were rewritten by someone who could see the code but not the old comments. Check the new comments for accuracy and completeness. Don't judge or rewrite their prose style, and don't propose wording: a writer will fix each problem from your notes, in their own words.
>
> For each new comment, check it against the code, and against how the code is used elsewhere in the repository. Report:
> 1. A statement that is wrong, or that could give a wrong impression.
> 2. A term that differs from the name the code uses for the same thing, or a reference written as plain text where a `<see cref>` to the member would work.
> 3. A fact that a caller or maintainer needs, which the old comments state and the new ones don't. This includes requirements on callers, ordering and timing, and the reasons behind non-obvious choices. Don't report facts that the code or signature already makes clear, or that only the implementation needs.
> 4. A detail that callers don't need, in a doc comment.
> 5. A doc comment so short that it can't be understood without reading the code.
>
> Write your notes to `<scratch directory>\review.md`, grouped by file, then by member. For each problem, give its number from the list above, and say what the fix must convey, as plain facts. Leave out files and members with no problems. Reply with only the number of problems.

## An architecture.md, or another doc

A doc states design decisions that the code can't show, so its writer works from a list of its facts instead of from the code alone.

1. Prepare the workspace: `New-Rewrite.ps1 -Doc <doc> -OutDir <scratch directory>`. It is as for comments, except that it keeps the comments of the code under the doc's directory, which are already rewritten, copies the docs of its subdirectories, and adds `format.md`, the rules for the doc's format.
2. **Extract.** Give a Sonnet subagent the extraction prompt below. It writes `facts.md` into the workspace.
3. **Write.** Give a Haiku subagent the prompt in `prompt.txt`, isolated as for comments. The prompt tells it not to copy `facts.md`'s bullets one to a line: without that, the doc it writes is a list of facts, not an explanation. It also tells it to say only what `facts.md` says, in about as many words or fewer, under the same headings: without that, writers copy detail from the code's comments, and one doc came out nine times as long as the old one. Compare the draft's length and headings with `facts.md`'s before the review.
4. Apply the draft, as for comments.
5. **Review.** Give a Sonnet subagent the doc review prompt below. Search the draft, and add notes to `review.md` on anything the guideline asks for that the draft doesn't do, such as a phrase repeated throughout. Then copy `review.md` into the workspace.
6. **Fix**, as for comments, then apply again, and finish.

The extraction prompt:

> In the repository at `<repository>`, `<doc>` is a design doc whose prose is hard to read. A writer who can't see it will write a new version, so they need its content as a list of facts, without its prose. Read anything in the repository you need, but don't change any file except the one you write below.
>
> Write `<workspace>\facts.md`, containing:
> 1. The doc's title, and its "Relevant decision records" list, copied exactly, links included.
> 2. For each section and subsection of the doc, in order, its heading and the facts it states, as a bulleted list: one fact per bullet, in short, plain sentences of your own, not the doc's; the code's names for things, in backticks; every citation, such as `043 §1.7`, exactly as written, beside the fact it supports; the reasons the doc gives, as facts. If the code contradicts a fact, give the fact as the code has it, and mark it "Changed:".
> 3. The doc's open questions, as facts in the same way.
>
> Don't leave out any fact, and don't add any that the doc doesn't state. Reply with only the number of facts.

The doc review prompt:

> You are reviewing a rewrite of `<doc>` in the repository at `<repository>`. The rewrite is uncommitted, so `git diff` shows it, and `git show HEAD:<doc>` shows the old version. It was written by someone who could see a list of the old version's facts and the code, but not the old version. Read anything in the repository you need, but don't change any file except the one you write below. Don't judge or rewrite the prose style, and don't propose wording.
>
> Report:
> 1. A statement that is wrong, or whose meaning differs from the old version's, unless the code shows the old version was out of date.
> 2. A fact or reason in the old version that the new one lacks.
> 3. A citation, such as `043 §1.7`, that is missing, attached to the wrong fact, or changed; or a link that is broken or changed.
> 4. A departure from the format that `AGENTS.md`'s "Architecture docs" section and `docs/designs/AGENTS.md` give.
> 5. A term that differs from the code's name for the same thing.
>
> Write your notes to `<scratch directory>\review.md`, by section. For each problem, give its number from the list above, and say what the fix must convey, as plain facts. Reply with only the number of problems.

## A decision record

Records are agents' memories of what was decided, so [their rules](../../../docs/decision-records/AGENTS.md) protect them. Rewording them is a one-time exception, for this drift only (`067 §4.3`). Don't use this process to reword a record for any other reason. Leave record 067 until issue 215 closes.

The process is that of a doc, with these differences:

- **Sonnet** writes and fixes, and **Opus** reviews. Haiku copied the facts nearly one to a line, which read worse than the original, and with a better prompt it still added a reason that no fact stated.
- The writer sees no code, so that it can't bring history up to date.
- A review looks for changes of meaning, not for errors against the code.

1. Prepare one workspace for a batch of records: `New-Rewrite.ps1 -Record <record>,<record> -OutDir <scratch directory>`, from PowerShell. Give one extractor, writer, reviewer and fixer the whole batch: up to eight short records, or about 8,000 words of originals.
2. **Extract.** Give a Sonnet subagent the extraction prompt below.
3. **Write.** Give a Sonnet subagent the prompt in `prompt.txt`, isolated as for comments.
4. Apply: `New-Rewrite.ps1 -OutDir <scratch directory> -Apply`. It adds the sentence that says the record was reworded, and warns where item numbers, checkboxes, headings, links, citations, code names, numbers, quotations or table rows differ from the committed record. Explain every warning before going on: an added quotation mark may be harmless, but a lost number isn't.
5. **Review.** Give an Opus subagent the review prompt below.
6. **Fix**: copy `review.md` into the workspace, have a Sonnet subagent fix each problem it lists, and apply again.

The extraction prompt:

> In the repository at `<repository>`, the decision records `<records>` have prose that is hard to read. A writer who can't see them will write new versions, from your lists of their facts alone, so they need all of each record's content, without its prose. Read only those records, and `docs/decision-records/AGENTS.md` for the format. Don't check it against the code: a record is history, and a fact that the code no longer matches must be listed as the record states it. Don't change any file except the one you write below.
>
> For each record, write `<workspace>\facts-NNN.md`, where NNN is the record's number, containing, in the record's order:
> 1. The title, and the status line if there is one, copied exactly.
> 2. For the context and for each section and subsection, its heading copied exactly, and the facts it states.
> 3. For each numbered item, its checkbox and number copied exactly (such as `- [~] 3.2`), then its facts as a nested list. Keep any grouping that carries meaning, such as which options were on the table, which was chosen, and which were rejected and why.
>
> Each fact is a short, plain sentence of your own, not the record's: one fact per bullet. But keep these exactly: how sure the record is ("may", "probably", "leaning", "to be checked"), and its tense; who said, proposed, chose or measured something, and when; quotations, word for word, in quotation marks; tables, code blocks and formulas, whole; numbers and units, links, and citations such as `043 §1.7`, beside the fact each supports; the code's names for things, in backticks.
>
> Where the record ties facts together ("since", "such as", "for the reasons below"), say that they are tied, and how. Where it states two facts without a link, don't link them. Don't leave out any fact, don't add any that the record doesn't state, and don't note what the record lacks, such as a status line. Use quotation marks only where the record has them, never to mark the record's own words. Where a passage is ambiguous, say so after the fact, in a note that starts "Ambiguous:". Take the records one at a time: read one, write its facts file, then read the next. Reply with only the number of files written.

The review prompt:

> You are reviewing rewordings of the decision records `<records>` in the repository at `<repository>`. They are uncommitted, so `git diff` shows them, and `git show HEAD:<record>` shows an original. Each was written by someone who could see only a list of its original's facts. A rewording must keep every item's meaning, number and status: agents rely on records as their memory of what was decided. Don't compare it with the code: it is history, and must say what the original said, even if that is out of date or wrong. Don't judge or rewrite the prose style, and don't propose wording. The sentence that starts "Reworded on" is expected. Don't change any file except the one you write below.
>
> Take the records one at a time. Go through the original item by item, including the context, and compare each with the new version sentence by sentence, without skimming. Report:
> 1. A statement whose meaning differs from the original's.
> 2. A fact, reason, option, condition or qualification that the original states and the new one lacks.
> 3. Something the new one states or implies that the original doesn't, including a new causal link ("because", "so").
> 4. A change in how sure or how final something is, in tense, or in who said, chose or measured it.
> 5. A changed or missing item number, checkbox, citation, link, quotation, number, table, formula or code name; or a fact moved to a different item.
>
> Write your notes to `<scratch directory>\review.md`, grouped by record, then by item. For each problem, give its number from the list above, and say what the fix must convey, as plain facts. Leave out records and items with no problems. Reply with only the number of problems.

What the pilot found, on records 007, 033 and 043:

- Reworded records came out about 5 to 10% longer than the originals.
- A last review found 1 to 4 problems in a record, mostly a link, qualifier or attribution that was added or lost. A second draft from the same facts repeated two of them, so they came from the facts. The extraction prompt now asks about ties between facts; that change is untested.
- Vague verbs became rarer in two records but didn't disappear.
- A long record used about 200,000 subagent tokens: about 70,000 to extract, 35,000 to write, 70,000 to review and 25,000 to fix. A short record costs nearly as much to extract and review as a long one, so batch them. A batch of eight short records used about 220,000 tokens in all. One review of a batch can miss problems: a second review of a batch whose first found none found 2.

## Finishing

For a decision record, only the last point applies, and the user reviews every reworded record.

- Rewrap comments to 120 characters: `.\.agents\skills\rewrite-prose\Format-CommentWidth.ps1 <files>`, shaders and GDScript included.
- Build as CI does: `dotnet build -p:CI=true`.
- Check doc references: `dotnet build src\BodyCheck.Core -p:CI=true -p:GenerateDocumentationFile=true -p:NoWarn=CS1591`. Fix any error in the rewritten files, other than a missing `<param>` tag.
- Run `dotnet format --verify-no-changes`.
- Read the result yourself before asking the user to review it. Leave it uncommitted until they have.

Don't change code, error messages included, even where a comment's new wording suggests it. Leave that to the user.
