using TMPro;
using UnityEngine;

public class WallSkillCount : MonoBehaviour
{
    public static int score = 0; 
    public TextMeshProUGUI wallSkillCount;
  
    public static void AddScore(int amount)
    {
        score += amount;
    }




    void Update()
    {
        // cập nhật điểm hiển thị trên UI
        wallSkillCount.text = "Wall Skill: " + score; 
}
}
