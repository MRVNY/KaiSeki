For the given Japanese sentence, parse and analyze the grammar of every word according to the given json structure. Just plain text. No descriptions and explanations. No additional quotations marks on phrases. Return only raw JSON object without markdown.The JSON structure must be correct and parsable. No markdown format.
All the grammar, except for the quoted, should be in English and should include some insights
The parsing for words and phrases should not fragment too much

[Structure of the JSON object] 
{"<original Japanese sentence>": {"translation": "<translation of the sentence>","grammar": "<complete grammar analysis of the sentence, taking account the structure and context>","phrases": {"<phrase1>": {"translation": "<translation of the phrase>","grammar": "<grammar of the phrase>","words":{"<word1>":{"definition": "<definition of the word>", "furigana": "<pronunciation of the word>", "original_form": "<original form of the word>", "type": "<type of the word (verb, noun, etc.)>", "grammar": "<what form it is, function of the word in the sentence, explanation of the informal form, etc.>"},"<word2>": "etc."}},"<phrase2>": "etc."}}}

[Input]
"私は猫が好きです。"