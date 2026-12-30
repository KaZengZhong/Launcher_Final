using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(EventTrigger))]
public class LocaleText : LocaleComponent, IPointerClickHandler
{
    // Components
    [SerializeField] public TextMeshProUGUI textBox;

    // Setting
    public string groupKey;
    public string stringKey;

    // Panels hidden during language change never receive OnLanguageChange; calling UpdateText here
    // ensures the text reflects the current locale when the panel is re-enabled.
    protected override void OnEnable()
    {
        base.OnEnable();
        UpdateText();
    }

    public string GetData()
    {
        return textBox.text;
    }
    public void SetText(string text)
    {
        textBox.text = text;
    }

    public override void UpdateText()
    {
        if (textBox == null) return;
        if(LocalizationController.instance.FetchString(groupKey, stringKey) != "")
        {
            textBox.text = LocalizationController.instance.FetchString(groupKey, stringKey);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        TMP_TextInfo textInfo = textBox.textInfo;
        int linkIndex = TMP_TextUtilities.FindIntersectingLink(textBox, eventData.position, null);

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = textInfo.linkInfo[linkIndex];
            Application.OpenURL(linkInfo.GetLinkID());
        }
    }
}
