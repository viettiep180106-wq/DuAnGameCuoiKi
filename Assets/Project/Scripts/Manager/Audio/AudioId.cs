/// <summary>
/// Mã định danh tập trung toàn bộ nhạc nền (BGM), Stinger và hiệu ứng âm thanh (SFX) trong game.
/// Người dùng gán AudioClip tương ứng cho từng AudioId qua SoundBank.asset trong Inspector.
/// </summary>
public enum AudioId
{
    None = 0,

    // BGM & Jingles (1..99)
    BGM_Home = 1,
    BGM_Combat_Normal = 2,
    BGM_Combat_Boss = 3,
    BGM_Discovery = 4,
    Jingle_Win = 10,
    Jingle_Lose = 11,

    // UI & Home Meta (100..199)
    UI_Click = 100,
    UI_Bar_Switch = 101,
    UI_SubTab_Switch = 102,
    UI_Home_Play = 103,
    UI_Popup_Open = 104,
    UI_Popup_Close = 105,
    UI_Error_Shake = 106,
    UI_Meta_Upgrade = 110,
    UI_Meta_Purchase = 111,
    UI_Gacha_Roll = 112,
    UI_Reward_Claim = 113,

    // Match-3 Board (200..299)
    Board_SlideIn = 200,
    Board_SlideOut = 201,
    Stone_Select = 202,
    Stone_Swap = 203,
    Stone_Swap_Invalid = 204,
    Stone_Match_Pop = 205,
    Energy_Fly = 206,
    Energy_Collect = 207,
    Stone_Locked = 208,
    Row_Frozen = 209,
    Board_Depleted_Alert = 210,
    Stone_Match_Fire = 211,
    Stone_Match_Ice = 212,
    Stone_Match_Metal = 213,
    Stone_Match_Wood = 214,
    Stone_Match_Earth = 215,

    // Combat, Waves & Skills (300..399)
    Wave_Marching = 300,
    Wave_Banner = 301,
    Turn_Player = 302,
    Turn_Enemy = 303,
    Skip_Turn = 304,
    Skill_Fire = 310,
    Skill_Ice = 311,
    Skill_Metal = 312,
    Skill_Wood = 313,
    Skill_Earth = 314,
    Skill_Ice_Break = 315,
    Hit_Normal = 320,
    Hit_Crit = 321,
    Hit_Counter = 322,
    Shield_Block = 323,
    Shield_Break = 324,
    Player_Heal = 325,
    Player_Shield_Block = 326,
    Enemy_Melee = 330,
    Enemy_Projectile = 331,
    Enemy_Special = 332,
    Enemy_Die = 333,
    Boss_Die = 334,

    // Narrative, Discovery Events & Win/Lose Details (400..499)
    Dialogue_Blip = 400,
    Dialogue_Next = 401,
    Dialogue_Skip = 402,
    Rune_Stone_Tap = 410,
    Rune_Stone_Crack = 411,
    Rune_Wheel_Tick = 412,
    Rune_Wheel_Win = 413,
    Rune_Card_Shuffle = 414,
    Rune_Card_Flip = 415,
    Rune_Chest_Open = 416,
    Rune_Envelope_Pick = 417,
    Event_Buff_Good = 418,
    Event_Debuff_Bad = 419,
    Win_Reward_Pop = 420,
    Win_Count_Tick = 421
}
