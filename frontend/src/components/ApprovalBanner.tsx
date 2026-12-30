import Alert from '@mui/material/Alert';

export interface ApprovalBannerProps {
  readonly approved: boolean;
}

export function ApprovalBanner({ approved }: ApprovalBannerProps) {
  return approved ? null : (
    <Alert severity="info" sx={{ mb: 2 }}>
      Waiting for approval by the administrator
    </Alert>
  );
}
