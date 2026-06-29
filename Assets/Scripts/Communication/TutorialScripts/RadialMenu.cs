using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class RadialMenu : MonoBehaviour
{
    [SerializeField] GameObject EntryPrefab;

    List<RadialMenuEntry> Entries;

    float Radius = 80f;

    [SerializeField] Player m_Player;
    private bool _isInitialized = false;
    private void Awake()
    {
        Entries = new();
        foreach (Pings ping in Enum.GetValues(typeof(Pings)))
        {
            if (ping == Pings.None) continue;

            GameObject entry = Instantiate(EntryPrefab, transform);
            RadialMenuEntry rme = entry.GetComponent<RadialMenuEntry>();
            CommunicationManager.IconsDictionary.TryGetValue(ping, out Texture icon);
            rme.SetPing(ping);
            rme.SetLabel(ping.ToString());
            rme.SetIcon(icon);
            rme.SetPlayer(m_Player);
            entry.SetActive(false);
            Entries.Add(rme);
        }
        Rearrange();
        _isInitialized = true;
    }
    void AddEntry(Pings pPingId, Player pPlayer)
    {
        // pre-create all entries on awake, hide them
        foreach (Pings ping in Enum.GetValues(typeof(Pings)))
        {
            if (ping == Pings.None) continue;

            GameObject entry = Instantiate(EntryPrefab, transform);
            RadialMenuEntry rme = entry.GetComponent<RadialMenuEntry>();
            CommunicationManager.IconsDictionary.TryGetValue(ping, out Texture icon);
            rme.SetPing(ping);
            rme.SetLabel(ping.ToString());
            rme.SetIcon(icon);
            rme.SetPlayer(m_Player);
            entry.SetActive(false);
            Entries.Add(rme);
        }
        Rearrange();
        _isInitialized = true;
    }
    Vector3 baseScaleEntries = new Vector3(1, 1, 1);
    public void Open()
    {
        if (!_isInitialized) return;
        foreach (RadialMenuEntry entry in Entries)
            entry.gameObject.SetActive(true);
        Rearrange();
    }
    public void Close()
    {
        if (!_isInitialized) return;
        foreach (RadialMenuEntry entry in Entries)
        { 
            entry.gameObject.SetActive(false);
            entry.transform.localScale = baseScaleEntries;
        }
    }
    void Rearrange()
    {
        float radiansOfSeparation = (Mathf.PI * 2) / Entries.Count;
        for (int i = 0; i < Entries.Count; i++)
        {
            float x = Mathf.Sin(radiansOfSeparation * i) * Radius;
            float y = Mathf.Cos(radiansOfSeparation * i) * Radius;

            Entries[i].GetComponent<RectTransform>().anchoredPosition = new Vector3(x, y, 0);
        }
    }
}
