import { BoardGoal } from '@/types'

/** What each goal asks, as the board would put it. Mirrors `Careers/Board.cs`. */
export const BOARD_GOAL_LABELS: Record<BoardGoal, string> = {
  [BoardGoal.None]: 'Hədəf yoxdur',
  [BoardGoal.Title]: 'Çempion olmaq',
  [BoardGoal.TopFour]: 'İlk dördlükdə bitirmək',
  [BoardGoal.TopHalf]: 'Cədvəlin yuxarı yarısında bitirmək',
  [BoardGoal.Survive]: 'Son üç yerdən yuxarıda bitirmək',
  [BoardGoal.Promotion]: 'Yüksəlmək: ilk üçlükdə bitirmək',
}
