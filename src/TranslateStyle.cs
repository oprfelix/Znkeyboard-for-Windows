using System;

namespace ZnKeyboard;

/// <summary>
/// How a translation to send should sound, with the same instructions as on iOS and the Mac.
/// Translations to read are always faithful. Auto adds nothing: as the text itself sounds.
/// </summary>
public enum TranslateStyle { Auto, Casual, Business, Polite, Concise }

public static class TranslateStyles
{
    public static readonly TranslateStyle[] All = Enum.GetValues<TranslateStyle>();

    /// <summary>The style saved under <paramref name="code"/> ("auto", "business"…); Auto for anything else.</summary>
    public static TranslateStyle ByCode(string? code) => Array.Find(All, style => style.Code() == code);

    public static string Code(this TranslateStyle style) => style.ToString().ToLowerInvariant();

    private static string? Instruction(TranslateStyle style) => style switch
    {
        TranslateStyle.Casual => "Casual. Write the way a native speaker texts a friend or family member: relaxed, warm, everyday words, contractions where the language has them. No business phrases or stiff courtesy, and no slang the user's text does not suggest.",
        TranslateStyle.Business => "Business. Write the way an experienced professional writes to a client or partner: clear, courteous, correct terms, complete sentences. Not stiff, wordy, or old-fashioned.",
        TranslateStyle.Polite => "Polite. Be considerate and tactful, softening requests, refusals, and apologies the way a courteous native speaker would, with the language's polite forms where it has them. Not servile or long-winded.",
        TranslateStyle.Concise => "Concise. Say it in as few words as sound natural: short, direct sentences, without filler or pleasantries. Keep every fact, number, question, and request.",
        _ => null,
    };

    /// <summary>What follows the translate prompt, which otherwise keeps the text's own tone.</summary>
    public static string Prompt(this TranslateStyle style) => Instruction(style) is { } instruction
        ? $"\n\n---\n\nStyle chosen by the user: {instruction}\n\n" +
          "This overrides any earlier instruction to keep the tone or level of formality, or to change as little as possible. " +
          "It changes only how the text sounds: keep the meaning and intent, and do not add facts, promises, greetings, or sign-offs that are not in the user's text."
        : "";
}
