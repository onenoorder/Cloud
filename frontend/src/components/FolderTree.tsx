import ChevronRightIcon from '@mui/icons-material/ChevronRight';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import FolderIcon from '@mui/icons-material/Folder';
import Collapse from '@mui/material/Collapse';
import IconButton from '@mui/material/IconButton';
import List from '@mui/material/List';
import ListItemButton from '@mui/material/ListItemButton';
import ListItemIcon from '@mui/material/ListItemIcon';
import ListItemText from '@mui/material/ListItemText';
import { useState } from 'react';
import { useFolderQuery } from '../hooks/useFolderQuery';
import { useRootFolder } from '../hooks/useRootFolder';

export interface FolderTreeProps {
  readonly selectedId?: string;
  readonly excludeId?: string;
  readonly onDark?: boolean;
  readonly onSelect: (folderId: string) => void;
}

interface TreeNodeProps extends FolderTreeProps {
  readonly folderId: string;
  readonly label: string;
  readonly depth: number;
}

function SubFolders(props: TreeNodeProps & { readonly expanded: boolean }) {
  const { data } = useFolderQuery(props.expanded ? props.folderId : undefined);
  const children = (data?.folders ?? []).filter((folder) => folder.id !== props.excludeId);
  return (
    <Collapse in={props.expanded} unmountOnExit>
      <List disablePadding>
        {children.map((folder) => (
          <TreeNode key={folder.id} {...props} folderId={folder.id} label={folder.name} depth={props.depth + 1} />
        ))}
      </List>
    </Collapse>
  );
}

function TreeNode(props: TreeNodeProps) {
  const [expanded, setExpanded] = useState(props.depth === 0);
  const Chevron = expanded ? ExpandMoreIcon : ChevronRightIcon;
  return (
    <>
      <ListItemButton selected={props.selectedId === props.folderId} onClick={() => props.onSelect(props.folderId)} sx={{ pl: 1 + props.depth * 2 }}>
        <IconButton size="small" color="inherit" aria-label={`${expanded ? 'Collapse' : 'Expand'} ${props.label}`} onClick={(e) => { e.stopPropagation(); setExpanded(!expanded); }}>
          <Chevron fontSize="small" />
        </IconButton>
        <ListItemIcon sx={{ minWidth: 32, color: props.onDark ? 'brand.contrastText' : 'folder.main' }}>
          <FolderIcon fontSize="small" />
        </ListItemIcon>
        <ListItemText primary={props.label} slotProps={{ primary: { noWrap: true } }} />
      </ListItemButton>
      <SubFolders {...props} expanded={expanded} />
    </>
  );
}

export function FolderTree(props: FolderTreeProps) {
  const { data: root } = useRootFolder();
  const node = root === undefined ? null : <TreeNode {...props} folderId={root.id} label="My files" depth={0} />;
  return <List component="nav" aria-label="Folders">{node}</List>;
}
