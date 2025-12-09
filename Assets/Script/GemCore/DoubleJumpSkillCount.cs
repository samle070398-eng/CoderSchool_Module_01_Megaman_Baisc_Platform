using TMPro;
using UnityEngine;

public class DoubleJumpSkillCount : MonoBehaviour
{
    public static int score = 0;
    public TextMeshProUGUI doubleJumpSkillCount;

    public static void AddScore(int amount)
    {
        score += amount;
    }




    void Update()
    {
        // cập nhật điểm hiển thị trên UI
        doubleJumpSkillCount.text = "Double Jump Skill: " + score;
    }
}
