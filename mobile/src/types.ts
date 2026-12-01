export interface PresentationState {
  type: 'state';
  machineName: string;
  app: string;
  fileName: string;
  inSlideshow: boolean;
  currentSlide: number;
  totalSlides: number;
  notes: string;
  laserActive: boolean;
}

export type LayoutMode =
  | 'remote'
  | 'notes'
  | 'current'
  | 'current_notes'
  | 'next_notes'
  | 'current_next'
  | 'current_next_notes';

export type CommandAction =
  | 'next'
  | 'prev'
  | 'start'
  | 'startCurrent'
  | 'end'
  | 'first'
  | 'blackScreen'
  | 'goto'
  | 'laserToggle'
  | 'laserMove'
  | 'laserSize'
  | 'leftClick'
  | 'rightClick';
