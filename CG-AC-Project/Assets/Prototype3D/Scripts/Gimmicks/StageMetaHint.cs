using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// 既存の StageInfo.cs を変更せずに、ステージごとの学習ヒントや紹介文を追加付与するメタデータ。
    /// </summary>
    public class StageMetaHint : MonoBehaviour
    {
        [SerializeField] private string gimmickTag = "きほん";
        [SerializeField] private string hintMessage = "ブロックをつないで ゴールをめざそう！";

        public string GimmickTag => gimmickTag;
        public string HintMessage => hintMessage;

        public void Configure(string tag, string hint)
        {
            gimmickTag = tag;
            hintMessage = hint;
        }
    }
}
