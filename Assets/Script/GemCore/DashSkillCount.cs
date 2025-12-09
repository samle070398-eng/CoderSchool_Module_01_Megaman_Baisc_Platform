using TMPro;
using UnityEngine;

public class DashSkillCount : MonoBehaviour
{
    public static int score = 0;
    public TextMeshProUGUI dashSkillCount;

    public static void AddScore(int amount)
    {
        score += amount;
    }




    void Update()
    {
        // cập nhật điểm hiển thị trên UI
        dashSkillCount.text = "Dash Skill: " + score;
    }
}
