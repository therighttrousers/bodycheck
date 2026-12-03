# Guideline 3, naming the overused verbs

- **A doc comment is a contract.** Write it for someone who will use the type or member without reading its implementation: what they must do or supply, what they get in return and, for a reusable type, when to use it. Leave out what the signature states and how the code works.
- **An inline comment explains what the code can't:** why, or what must stay true. Most code needs none.
- **A doc states what is true now**, in the present tense, with each reason in the sentence that states its rule.
- **Write plain, standard English:**
  - One idea per sentence, in the active voice.
  - One name for each thing: the code's name, where it has one.
  - Don't drop words to shorten a sentence: "while no hold is open", not "while none is".
  - Use the standard technical term: "shortest path", not "best way".
  - Prefer a precise verb to a general one. These are overused here:
    - "hold": contain, store, own; or "is true", "is pressed"
    - "keep": store, retain, preserve, leave unchanged, continue
    - "go": belong in, move, run, be passed to
    - "ask": request, call, query, require
    - "say": state, specify, return, report
    - "take": receive, accept, require, last

    They are fine in their literal sense, such as a player who holds a button, or what a line of dialogue says.
- **Don't cite decision records in code.** A record is permanent, but a later one can supersede it, and a comment that cites it then goes stale. Where a comment needs the design behind the code, link the design doc that states it, which is kept current; otherwise explain in the comment itself.
