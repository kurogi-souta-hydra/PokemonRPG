using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BattleState
{
    Start,
    PlayerAction, // 行動選択
    PlayerMove,   // 技選択
    EnemyMove,
    Busy,
}


public class BattleSystem : MonoBehaviour
{
    [SerializeField] BattleUnit playerUnit;
    [SerializeField] BattleUnit enemyUnit;
    [SerializeField] BattleHud playerHud;
    [SerializeField] BattleHud enemyHud;
    [SerializeField] BattleDialogBox dialogBox;
    
    BattleState state;
    int currentAction; // 0:Fight, 1:Run
    int currentMove; // 0:左上, 1:右上 2:左下, 3:右下 の技
    
    
    private void Start()
    {
        StartCoroutine(SetupBattle());
    }

    IEnumerator SetupBattle()
    {
        state = BattleState.Start;
        
        // モンスターの生成と描画
        playerUnit.Setup();
        enemyUnit.Setup();
        // HUDの描画
        playerHud.SetData(playerUnit.Pokemon);
        enemyHud.SetData(enemyUnit.Pokemon);
        dialogBox.SetMoveNames(playerUnit.Pokemon.Moves);
        yield return(dialogBox.TypeDialog($"やせいの{enemyUnit.Pokemon.Base.Name}があらわれた"));
        PlayerAction();
        
     }
     
     void PlayerAction()
     {
        state = BattleState.PlayerAction;
        dialogBox.EnableActionSelector(true);
        StartCoroutine(dialogBox.TypeDialog("どうする？"));
     }
     
     void PlayerMove()
     {
         state = BattleState.PlayerMove;
         dialogBox.EnableDialogText(false);
         dialogBox.EnableActionSelector(false);
         dialogBox.EnableMoveSelector(true);
     }
     
     // PlayerMoveの実行
     IEnumerator PerformPlayerMove()
     {
         state = BattleState.Busy;
         
         // 技を決定
         Move move = playerUnit.Pokemon.Moves[currentMove];
         yield return(dialogBox.TypeDialog($"{playerUnit.Pokemon.Base.Name}は{move.Base.Name}をつかった"));         
         playerUnit.PlayerAttackAnimation();
         yield return new WaitForSeconds(0.7f);
         enemyUnit.PlayerHitAnimation();
         // Enemyダメージ計算
         DamageDetails damageDetails = enemyUnit.Pokemon.TakeDamage(move, playerUnit.Pokemon);
         // HP反映
         yield return enemyHud.UpdateHP();
         // 相性/クリティカルのメッセージ
         yield return ShowDamageDetails(damageDetails);
         
         // 戦闘不能ならメッセージ
         if (damageDetails.Fainted)
         {
             yield return(dialogBox.TypeDialog($"{enemyUnit.Pokemon.Base.Name}は戦闘不能"));
             enemyUnit.PlayerFaintAnimation();
         }
         else
         {
             // それ以外ならEnemyMove
             StartCoroutine(EnemyMove());
         }
     }
     
     IEnumerator EnemyMove()
     {
         state = BattleState.EnemyMove;
         
         // 技を決定:ランダム
         Move move = enemyUnit.Pokemon.GetRandomMove();
         yield return(dialogBox.TypeDialog($"{enemyUnit.Pokemon.Base.Name}は{move.Base.Name}をつかった"));         
         enemyUnit.PlayerAttackAnimation();
         yield return new WaitForSeconds(0.7f);
         playerUnit.PlayerHitAnimation();
         // Enemyダメージ計算
         DamageDetails damageDetails = playerUnit.Pokemon.TakeDamage(move, enemyUnit.Pokemon);
         // HP反映
         yield return playerHud.UpdateHP();
         // 相性/クリティカルのメッセージ
         yield return ShowDamageDetails(damageDetails);
         
         // 戦闘不能ならメッセージ
         if (damageDetails.Fainted)
         {
             yield return(dialogBox.TypeDialog($"{playerUnit.Pokemon.Base.Name}は戦闘不能"));
             playerUnit.PlayerFaintAnimation();
         }
         else
         {
             // それ以外なら
             PlayerAction();
         }
     }
     
     IEnumerator ShowDamageDetails(DamageDetails damageDetails)
     {
         if(damageDetails.Critical > 1f)
         {
             yield return dialogBox.TypeDialog($"急所にあたった");
         }
         if (damageDetails.TypeEffectiveness > 1f)
         {
             yield return dialogBox.TypeDialog($"効果はバツグンだ");
         }
         else if (damageDetails.TypeEffectiveness < 1f)
         {
             yield return dialogBox.TypeDialog($"効果はいまひとつ");
         }
     }
     
     private void Update()
     {
         if (state == BattleState.PlayerAction)
         {
             HandleActionSelection();
         }
         else if (state == BattleState.PlayerMove)
         {
             HandleMoveSelection();
         }
     }
     
     // PlayerActionでの行動を処理する
     void HandleActionSelection()
     {
         // 下を入力するとRun, 上を入力するとFightになる
         // 0:Fight,
         // 1:Run
         if (Input.GetKeyDown(KeyCode.DownArrow))
         {
             if (currentAction < 1)
             {
                 currentAction++;
             }
             
         }
         
         if(Input.GetKeyDown(KeyCode.UpArrow))
         {
             if (currentAction > 0)
             {
                 currentAction--;
             }
         }
         // 色を付けてどちらを選択しているかわかるようにする
         dialogBox.UpdateActionSelection(currentAction);
         
         if (Input.GetKeyDown(KeyCode.Z))
         {
             if (currentAction == 0)
             {
                 PlayerMove();
             }
         }
     }
     
     // 0:左上, 1:右上 2:左下, 3:右下 の技
     void HandleMoveSelection()
     {
         // 下を入力するとRun, 上を入力するとFightになる
         // 0:Fight,
         // 1:Run
         if(Input.GetKeyDown(KeyCode.RightArrow))
         {
             if (currentMove < playerUnit.Pokemon.Moves.Count - 1)
             {
                 currentMove++;
             }
             
         }
         
         if(Input.GetKeyDown(KeyCode.LeftArrow))
         {
             if (currentMove > 0)
             {
                 currentMove--;
             }
         }
         
         
         else if(Input.GetKeyDown(KeyCode.DownArrow))
         {
             if (currentMove < playerUnit.Pokemon.Moves.Count - 2)
             {
                 currentMove += 2;
             }
             
         }
         
         else if(Input.GetKeyDown(KeyCode.UpArrow))
         {
             if (currentMove > 1)
             {
                 currentMove -= 2;
             }
         }
         dialogBox.UpdateMoveSelection(currentMove, playerUnit.Pokemon.Moves[currentMove]);
         
         if (Input.GetKeyDown(KeyCode.Z))
         {
             // 技決定
             // ・技選択のUIは非表示
             dialogBox.EnableMoveSelector(false);
             // ・メッセージ復活
             dialogBox.EnableDialogText(true);
             //・技決定の処理
             StartCoroutine(PerformPlayerMove());
         }
     }
}