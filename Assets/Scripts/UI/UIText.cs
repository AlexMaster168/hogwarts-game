using UnityEngine;

// Подгонка текста под прямоугольник: сначала одна строка с небольшим уменьшением шрифта,
// потом перенос по словам (слово не режется), и только в крайнем случае — минимальный размер.
public static class UIText
{
    // Только одна строка: шрифт уменьшается, пока текст не влезет по ширине.
    public static void FitLine(GUIStyle st, Rect r, string t, int baseSize, int minSize)
    {
        var content = new GUIContent(t);
        st.wordWrap = false;
        for (int size = baseSize; size >= minSize; size--)
        {
            st.fontSize = size;
            if (st.CalcSize(content).x <= r.width) return;
        }
        st.fontSize = minSize;
    }

    public static void Fit(GUIStyle st, Rect r, string t, int baseSize, int minSize)
    {
        var content = new GUIContent(t);
        st.wordWrap = false;
        int floor1 = Mathf.Max(minSize, Mathf.RoundToInt(baseSize * 0.78f));
        for (int size = baseSize; size >= floor1; size--)
        {
            st.fontSize = size;
            if (st.CalcSize(content).x <= r.width) return;
        }
        if (t.IndexOf(' ') >= 0)
        {
            st.wordWrap = true;
            var words = t.Split(' ');
            for (int size = baseSize; size >= minSize; size--)
            {
                st.fontSize = size;
                bool ok = true;
                foreach (var w in words) if (st.CalcSize(new GUIContent(w)).x > r.width) { ok = false; break; }
                if (ok && st.CalcHeight(content, r.width) <= r.height) return;
            }
        }
        st.wordWrap = false;
        for (int size = floor1; size >= minSize; size--)
        {
            st.fontSize = size;
            if (st.CalcSize(content).x <= r.width) return;
        }
        st.fontSize = minSize;
    }
}
